using ChessLite.Parsing;
using ChessLite.Primitives;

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
}
