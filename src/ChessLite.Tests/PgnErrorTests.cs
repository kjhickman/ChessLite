using System.Runtime.ExceptionServices;
using ChessLite.Parsing;
using ChessLite.State;
using TUnit.Assertions.Enums;

namespace ChessLite.Tests;

public class PgnErrorTests
{
    private const string BlackToMove = "[FEN \"4k3/8/8/8/8/8/8/4K3 b - - 0 1\"]\n\n";

    private static readonly string[] MalformedGames =
    [
        "1. e4 e5 2. Nf9 *",
        "1. e4 {unterminated",
        "1. e4 (1. d4 d5 *",
        "1. e4 ) e5 *",
        "1. e4 $ e5 *",
        "1. e4 $256 e5 *",
        "1. e4 $99999999999999999999 e5 *",
        "[Result \"1-0\"]\n\n1. e4 e5 0-1",
        "[FEN \"not a fen\"]\n\n*",
        "[FEN \"8/8/8/8/8/8/8/8 w - - 0 1\"]\n\n*",
        "[Variant \"Crazyhouse\"]\n\n1. e4 *",
        "[Site \"Here\" and more]\n\n1. e4 *",
        "[Event \"A\"]\n[Event \"B\"]\n\n1. e4 *",
        "[Event \"No bracket\"",
        "[Event \"Cut off",
    ];

    [Test]
    [Arguments("1. e4 e5 2. Nf9 *", "SAN 'Nf9' at ply 3 has no valid destination square.")]
    [Arguments("1. e4 e5 2.Ke3 *", "SAN 'Ke3' at ply 3 matches no legal move.")]
    [Arguments("1. e4 e5 2. Bc5+ *", "SAN 'Bc5+' at ply 3 matches no legal move.")]
    [Arguments(BlackToMove + "1... Kd7 2. Kz2 *", "SAN 'Kz2' at ply 2 has no valid destination square.")]
    [Arguments("1. e4 {unterminated", "Unterminated PGN comment '{' after ply 1.")]
    [Arguments("{unterminated", "Unterminated PGN comment '{' before the first move.")]
    [Arguments("1. e4 e5 (2. d4 d5 *", "Unterminated PGN variation '(' after ply 2.")]
    [Arguments("1. e4 ) e5 *", "Unexpected PGN variation end ')' after ply 1.")]
    [Arguments("1. e4 [Event \"x\"] *", "Unexpected PGN tag '[' after ply 1.")]
    [Arguments("1. e4 1-0 1... e5", "Unexpected PGN text '1...' after the result '1-0'.")]
    [Arguments("1. e4 * {unterminated", "Unterminated PGN comment '{' after ply 1.")]
    [Arguments("[Result \"2-0\"]\n\n1. e4 *", "Invalid PGN Result tag '2-0'.")]
    [Arguments("[Result \"1-0\"]\n\n1. e4 e5 0-1", "PGN Result tag '1-0' does not match the movetext result '0-1'.")]
    [Arguments("[FEN \"not a fen\"]\n\n*", "Invalid PGN FEN tag 'not a fen'.")]
    [Arguments("[Site \"Here\" and more]\n\n1. e4 *", "Invalid PGN tag '[Site \"Here\" and more]'.")]
    [Arguments("[Event \"Cut off", "Invalid PGN tag '[Event \"Cut off'.")]
    [Arguments("[Event", "Invalid PGN tag '[Event'.")]
    [Arguments("[Event \"No bracket\"", "Invalid PGN tag '[Event \"No bracket\"'.")]
    [Arguments("[Event \"A\"]\n[Event \"B\"]\n\n1. e4 *", "Duplicate PGN tag 'Event'.")]
    [Arguments("[Bad-Name \"value\"]\n\n*", "Invalid PGN header name 'Bad-Name'.")]
    public async Task Parse_MalformedPgn_ThrowsMessageNamingTheTokenAndItsPly(string pgn, string message)
    {
        var exception = Assert.Throws<ArgumentException>(() => Pgn.Parse(pgn));

        await Assert.That(exception.Message).IsEqualTo($"{message} (Parameter 'pgn')");
        await Assert.That(exception.ParamName).IsEqualTo("pgn");
    }

    [Test]
    [Arguments("$")]
    [Arguments("$256")]
    [Arguments("$99999999999999999999")]
    public async Task Parse_MalformedNag_ThrowsWithTheTokenAndPly(string nag)
    {
        var pgn = $"1. e4 {nag} e5 *";
        var message = $"Invalid PGN NAG '{nag}' after ply 1.";
        var entry = Pgn.ReadGames(new StringReader(pgn)).Single();

        var directException = Assert.Throws<ArgumentException>(() => Pgn.Parse(pgn));
        var entryException = Assert.Throws<ArgumentException>(() => entry.Parse());

        await Assert.That(directException.Message).IsEqualTo($"{message} (Parameter 'pgn')");
        await Assert.That(entryException.Message).IsEqualTo(message);
        await Assert.That(entry.TryParse(out _)).IsFalse();
    }

    [Test]
    public async Task Parse_UnsupportedVariant_ThrowsNotSupported()
    {
        var exception = Assert.Throws<NotSupportedException>(() => Pgn.Parse("[Variant \"Crazyhouse\"]\n\n1. e4 *"));

        await Assert.That(exception.Message).IsEqualTo("PGN variant 'Crazyhouse' is not supported.");
    }

    [Test]
    public async Task Parse_UnplayableFenTag_ThrowsPositionValidation()
    {
        var exception = Assert.Throws<PositionValidationException>(() => Pgn.Parse("[FEN \"8/8/8/8/8/8/8/8 w - - 0 1\"]\n\n*"));

        await Assert.That(exception.Errors.HasFlag(PositionValidationError.MissingWhiteKing)).IsTrue();
    }

    [Test]
    public async Task TryParse_MalformedPgn_ReturnsFalseWithoutThrowingInternally()
    {
        string[] games = [.. MalformedGames, "1. e4 1-0 1... e5", "1. e4 * {unterminated"];
        var results = new List<bool>();

        var thrown = CountFirstChanceExceptions(() =>
        {
            foreach (var pgn in games)
            {
                results.Add(Pgn.TryParse(pgn, out var record) || record is not null);
            }
        });

        await Assert.That(results).IsEquivalentTo(games.Select(_ => false), CollectionOrdering.Matching);
        await Assert.That(thrown).IsEqualTo(0);
    }

    [Test]
    public async Task CountFirstChanceExceptions_ParseOfMalformedPgn_CountsTheThrow()
    {
        var thrown = CountFirstChanceExceptions(() =>
        {
            try
            {
                Pgn.Parse(MalformedGames[0]);
            }
            catch (ArgumentException)
            {
            }
        });

        await Assert.That(thrown).IsEqualTo(1);
    }

    [Test]
    public async Task ReadGames_FileMixingGoodAndMalformedGames_ParsesWithoutThrowingInternally()
    {
        var games = new List<string>();
        foreach (var malformed in MalformedGames)
        {
            games.Add("[Event \"Good\"]\n\n1. e4 e5 2. Nf3 Nc6 *");
            games.Add(malformed.StartsWith('[') ? malformed : "[Event \"Bad\"]\n\n" + malformed);
        }

        var file = string.Join("\n\n", games) + "\n";
        var parsed = new List<bool>();

        var thrown = CountFirstChanceExceptions(() =>
        {
            foreach (var entry in Pgn.ReadGames(new StringReader(file)))
            {
                parsed.Add(entry.TryParse(out _));
            }
        });

        await Assert.That(thrown).IsEqualTo(0);
        await Assert.That(parsed).IsEquivalentTo(games.Select((_, index) => index % 2 == 0), CollectionOrdering.Matching);
    }

    [Test]
    public async Task EntryParse_MalformedMove_ThrowsMessageWithPlyAndNoParamName()
    {
        var entry = Pgn.ReadGames(new StringReader("[Event \"Bad\"]\n\n1. e4 e5 2. Nf9 *\n")).Single();

        var exception = Assert.Throws<ArgumentException>(() => entry.Parse());

        await Assert.That(exception.Message).IsEqualTo("SAN 'Nf9' at ply 3 has no valid destination square.");
        await Assert.That(exception.ParamName).IsNull();
    }

    [Test]
    public async Task EntryParse_MalformedTag_ThrowsMessageQuotingTheTag()
    {
        var entry = Pgn.ReadGames(new StringReader("[Event \"Broken\" x]\n\n1. e4 *\n")).Single();

        var exception = Assert.Throws<ArgumentException>(() => entry.Parse());

        await Assert.That(exception.Message).IsEqualTo("Invalid PGN tag '[Event \"Broken\" x]'.");
        await Assert.That(exception.ParamName).IsNull();
    }

    [Test]
    public async Task EntryParse_TagPairMissingItsBracket_ThrowsMessageQuotingTheTag()
    {
        var entries = Pgn.ReadGames(new StringReader("[Event \"No bracket\"\n\n[Event \"Next\"]\n\n1. e4 *\n")).ToList();

        var exception = Assert.Throws<ArgumentException>(() => entries[0].Parse());

        await Assert.That(exception.Message).IsEqualTo("Invalid PGN tag '[Event \"No bracket\"'.");
        await Assert.That(entries[1].TryParse(out _)).IsTrue();
    }

    [Test]
    public async Task FromGame_InvalidHeaderName_ThrowsWithHeadersParamName()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => Pgn.FromGame(new Game(), headers: [new KeyValuePair<string, string>("Bad-Name", "x")]));

        await Assert.That(exception.ParamName).IsEqualTo("headers");
    }

    private static int CountFirstChanceExceptions(Action action)
    {
        var thread = Environment.CurrentManagedThreadId;
        var count = 0;
        void Count(object? sender, FirstChanceExceptionEventArgs args)
        {
            if (Environment.CurrentManagedThreadId == thread)
            {
                count++;
            }
        }

        AppDomain.CurrentDomain.FirstChanceException += Count;
        try
        {
            action();
        }
        finally
        {
            AppDomain.CurrentDomain.FirstChanceException -= Count;
        }

        return count;
    }
}
