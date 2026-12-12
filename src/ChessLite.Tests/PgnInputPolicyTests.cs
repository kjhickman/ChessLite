using ChessLite.Parsing;
using ChessLite.Primitives;
using TUnit.Assertions.Enums;

namespace ChessLite.Tests;

public class PgnInputPolicyTests
{
    private const string Promotion = "[FEN \"1n5k/P7/8/8/8/8/8/K7 w - - 0 1\"]\n\n";

    [Test]
    [Arguments("[Site \"C:\\games\"]\n\n*", "C:\\games")]
    [Arguments("[Site \"C:\\\\games\"]\n\n*", "C:\\games")]
    [Arguments("[Site \"a \\\"b\\\" \\c\"]\n\n*", "a \"b\" \\c")]
    public async Task Parse_TagValueWithBackslash_KeepsUnrecognizedEscapesAsWritten(string pgn, string site)
    {
        var record = Pgn.Parse(pgn);
        var entry = Pgn.ReadGames(new StringReader(pgn)).Single();

        await Assert.That(record.Headers["Site"]).IsEqualTo(site);
        await Assert.That(entry.Headers["Site"]).IsEqualTo(site);
    }

    [Test]
    public async Task Parse_TagValueWithBackslashBeforeClosingQuote_IsUnterminated()
    {
        const string pgn = "[Site \"C:\\\"]\n\n*";

        var exception = Assert.Throws<ArgumentException>(() => Pgn.Parse(pgn));

        await Assert.That(exception.Message).IsEqualTo("Invalid PGN tag '[Site \"C:\\\"]'. (Parameter 'pgn')");
        await Assert.That(Pgn.ReadGames(new StringReader(pgn)).Single().TryParse(out _)).IsFalse();
    }

    [Test]
    [Arguments(Promotion + "1. a8Q *", PromotedPieceType.Queen)]
    [Arguments(Promotion + "1. axb8=n *", PromotedPieceType.Knight)]
    public async Task Parse_PromotionWithoutEqualsOrLowercaseAfterIt_IsAccepted(string pgn, PromotedPieceType promotion)
    {
        var record = Pgn.Parse(pgn);

        await Assert.That(record.Mainline.Single().PromotedPieceType).IsEqualTo(promotion);
    }

    [Test]
    public async Task Parse_LowercasePromotionWithoutEquals_ThrowsWithTheMove()
    {
        var exception = Assert.Throws<ArgumentException>(() => Pgn.Parse(Promotion + "1. a8q *"));

        await Assert.That(exception.Message).IsEqualTo("SAN 'a8q' at ply 1 has an invalid promotion. (Parameter 'pgn')");
    }

    [Test]
    [Arguments("1. e4 $1 e5 $14 *", 2)]
    [Arguments("1. e4 $0 e5 $255 *", 2)]
    [Arguments("1. e4 $007 e5 $00000000000000000000255 *", 2)]
    [Arguments("1.e4 e5 2.Nf3 2...Nc6 10.Bb5 *", 5)]
    public async Task Parse_AsciiMoveNumbersAndNags_AreAccepted(string pgn, int plies)
    {
        var record = Pgn.Parse(pgn);

        await Assert.That(record.Mainline.Count).IsEqualTo(plies);
    }

    [Test]
    public async Task Parse_VariationWithInvalidSanAndNags_SkipsVariation()
    {
        var record = Pgn.Parse("1. e4 (1. Kh9 $ $256) e5 *");

        await Assert.That(record.Mainline.Count).IsEqualTo(2);
    }

    [Test]
    [Arguments("\u0661. e4 *", "SAN '\u0661.' at ply 1 has no valid destination square.")]
    [Arguments("1. e4 $\u0661 *", "Invalid PGN NAG '$\u0661' after ply 1.")]
    [Arguments("1. e4 $e5 *", "Invalid PGN NAG '$e5' after ply 1.")]
    public async Task Parse_NonAsciiMoveNumbersAndMalformedNags_AreRejected(string pgn, string message)
    {
        var exception = Assert.Throws<ArgumentException>(() => Pgn.Parse(pgn));

        await Assert.That(exception.Message).IsEqualTo($"{message} (Parameter 'pgn')");
    }

    [Test]
    [Arguments("\n")]
    [Arguments("\r\n")]
    [Arguments("\r")]
    public async Task Parse_FirstColumnPercentOutsideBraceComments_SkipsEscapeLines(string newline)
    {
        const string source = """
            % ignored before tags
            [Event "50% bonus"]
            % [Event "ignored between tags"]
            [Site
            % ignored inside a multiline tag
            "London"]

            1. e4 {book}
            % {ignored in movetext
            e5 1-0
            % ignored after result
            """;
        var pgn = source.ReplaceLineEndings(newline);
        var streamed = Pgn.ReadGames(new StringReader(pgn)).Single().Parse();

        await Assert.That(streamed.Mainline.Select(move => move.ToString())).IsEquivalentTo(["e2e4", "e7e5"], CollectionOrdering.Matching);
        await Assert.That(streamed.Headers["Event"]).IsEqualTo("50% bonus");
        await Assert.That(streamed.Headers["Site"]).IsEqualTo("London");
        await Assert.That(streamed.Result).IsEqualTo(PgnResult.WhiteWins);
        await Assert.That(streamed.Comments).IsEquivalentTo(["book", null], CollectionOrdering.Matching);

        var parsed = Pgn.TryParse(pgn, out var tried);
        await Assert.That(parsed).IsTrue();
        foreach (var record in new[] { tried!, Pgn.Parse(pgn) })
        {
            await Assert.That(record.Mainline).IsEquivalentTo(streamed.Mainline, CollectionOrdering.Matching);
            await Assert.That(record.Headers.AsEnumerable()).IsEquivalentTo(streamed.Headers.AsEnumerable());
            await Assert.That(record.Result).IsEqualTo(streamed.Result);
            await Assert.That(record.Comments).IsEquivalentTo(streamed.Comments, CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Parse_FirstColumnPercentInsideBraceComment_KeepsTheComment()
    {
        const string pgn = "1. e4 {book\n% still a comment} e5 *";
        var direct = Pgn.Parse(pgn);
        var streamed = Pgn.ReadGames(new StringReader(pgn)).Single().Parse();

        await Assert.That(direct.Comments[0]).IsEqualTo("book\n% still a comment");
        await Assert.That(streamed.Comments[0]).IsEqualTo(direct.Comments[0]);
        await Assert.That(streamed.Mainline).IsEquivalentTo(direct.Mainline, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(" % not an escape\n1. e4 *")]
    [Arguments("1. e4 % not an escape\ne5 *")]
    [Arguments("{before the game\n}% not an escape\n1. e4 *")]
    public async Task TryParse_PercentBeyondFirstColumn_DoesNotSkipTheLine(string pgn)
    {
        await Assert.That(Pgn.TryParse(pgn, out _)).IsFalse();
        await Assert.That(Pgn.ReadGames(new StringReader(pgn)).Single().TryParse(out _)).IsFalse();
    }
}
