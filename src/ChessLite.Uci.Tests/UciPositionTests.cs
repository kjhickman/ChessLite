using ChessLite.Parsing;

namespace ChessLite.Uci.Tests;

public class UciPositionTests
{
    private const string AfterE4 = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1";
    private const string KingsAndPawn = "4k3/8/8/8/8/8/4P3/4K3 b - - 0 12";
    private const string Rooks = "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1";
    private const string KingOnB1 = "rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1";

    [Test]
    public async Task ToString_StandardStart_WritesStartpos()
    {
        var game = new Game();
        var start = game.Position.Clone();
        game.MakeUciMove("e2e4");
        game.MakeUciMove("e7e5");

        await Assert.That(new UciCommand.Position(start, [], chess960: false).ToString()).IsEqualTo("position startpos");
        await Assert.That(new UciCommand.Position(start, [.. game.GetMoveHistory()], chess960: false).ToString())
            .IsEqualTo("position startpos moves e2e4 e7e5");
    }

    [Test]
    public async Task ToString_OtherStart_WritesItsFen()
    {
        var start = Fen.Parse(KingsAndPawn);
        var game = new Game(start);
        game.MakeUciMove("e8d7");

        var position = new UciCommand.Position(start, [.. game.GetMoveHistory()], chess960: false);

        await Assert.That(position.ToString()).IsEqualTo($"position fen {KingsAndPawn} moves e8d7");
    }

    [Test]
    [Arguments(false, "e1g1 e8c8")]
    [Arguments(true, "e1h1 e8a8")]
    public async Task ToString_Castles_AreWrittenInTheFormAskedFor(bool chess960, string castles)
    {
        var start = Fen.Parse(Rooks);
        var game = new Game(start);
        game.MakeUciMove("e1g1");
        game.MakeUciMove("e8c8");

        var position = new UciCommand.Position(start, [.. game.GetMoveHistory()], chess960);

        await Assert.That(position.ToString()).IsEqualTo($"position fen {Rooks} moves {castles}");
    }

    [Test]
    public async Task ToString_StartChangedAfterwards_WritesTheStartItWasCreatedWith()
    {
        var game = new Game();
        var position = new UciCommand.Position(game.Position, [], chess960: false);

        game.MakeUciMove("e2e4");

        await Assert.That(position.ToString()).IsEqualTo("position startpos");
    }

    [Test]
    [Arguments("POSITION STARTPOS MOVES e2e4", "position startpos moves e2e4")]
    [Arguments("position  startpos please\tmoves  e2e4   e7e5", "position startpos moves e2e4 e7e5")]
    [Arguments("position FEN  " + KingsAndPawn + "  Moves e8d7", "position fen " + KingsAndPawn + " moves e8d7")]
    [Arguments("position startpos moves E7E9x", "position startpos moves E7E9x")]
    [Arguments("position fen moves e2e4", "position fen moves e2e4")]
    [Arguments("position fen moves", "position fen moves")]
    public async Task ToString_LineRead_WritesTheNamesAsUciDoesAndTheMovesAsSent(string line, string expected)
    {
        await Assert.That(Read(line).ToString()).IsEqualTo(expected);
    }

    [Test]
    [Arguments("position startpos", "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 0)]
    [Arguments("position startpos moves", "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 0)]
    [Arguments("position\tstartpos  moves\te2e4", AfterE4, 1)]
    [Arguments("POSITION STARTPOS MOVES E2E4", AfterE4, 1)]
    [Arguments("position startpos please moves e2e4", AfterE4, 1)]
    [Arguments("position fen " + KingsAndPawn, KingsAndPawn, 0)]
    [Arguments("position fen 4k3/P7/8/8/8/8/8/4K3 w - - 0 1 moves a7a8Q", "Q3k3/8/8/8/8/8/8/4K3 b - - 0 1", 1)]
    [Arguments("position fen " + Rooks + " moves e1g1 e8c8", "2kr3r/8/8/8/8/8/8/R4RK1 w - - 2 2", 2)]
    public async Task TrySetUp_LineRead_SetsUpTheGame(string line, string fen, int moveCount)
    {
        var game = new Game(Fen.Parse(KingOnB1));

        var isSetUp = Read(line).TrySetUp(game, chess960: false, out var problem);

        await Assert.That(isSetUp).IsTrue();
        await Assert.That(problem).IsNull();
        await Assert.That(Fen.Format(game)).IsEqualTo(fen);
        await Assert.That(game.MoveCount).IsEqualTo(moveCount);
    }

    [Test]
    [Arguments("position fen " + Rooks + " moves e1h1 e8a8", "2kr3r/8/8/8/8/8/8/R4RK1 w - - 2 2")]
    [Arguments("position fen " + KingOnB1 + " moves b1a1 b8a8", "2kr3r/pppppppp/8/8/8/8/PPPPPPPP/2KR3R w - - 2 2")]
    [Arguments("position fen rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w KQkq - 0 1 moves b1a1 b8a8", "2kr3r/pppppppp/8/8/8/8/PPPPPPPP/2KR3R w - - 2 2")]
    public async Task TrySetUp_Chess960Castles_AreReadAsTheKingTakingItsRook(string line, string fen)
    {
        var game = new Game();

        var isSetUp = Read(line).TrySetUp(game, chess960: true, out _);

        await Assert.That(isSetUp).IsTrue();
        await Assert.That(Fen.Format(game)).IsEqualTo(fen);
    }

    [Test]
    [Arguments("garbage")]
    [Arguments("8/8/8/8/8/8/8/8 w - - 0 1")]
    [Arguments("4k3/8/8/8/8/8/8/4K3 w - - 0 1 extra words")]
    public async Task TrySetUp_BadFen_ReportsItAndLeavesTheGameUnchanged(string fen)
    {
        var game = new Game();
        game.MakeUciMove("e2e4");

        var isSetUp = Read($"position fen {fen} moves e7e5").TrySetUp(game, chess960: false, out var problem);

        await Assert.That(isSetUp).IsFalse();
        await Assert.That(problem).IsEqualTo(MessageOfParsing(fen));
        await Assert.That(Fen.Format(game)).IsEqualTo(AfterE4);
        await Assert.That(game.MoveCount).IsEqualTo(1);
    }

    [Test]
    [Arguments("position startpos moves e2e4 e2e4 e7e5", "illegal move: e2e4")]
    [Arguments("position startpos moves e2e4 E7E9x e7e5", "illegal move: E7E9x")]
    [Arguments("position startpos moves e2e4\nquit", "illegal move: quit")]
    public async Task TrySetUp_IllegalMove_ReportsItAsSentAndKeepsTheMovesBeforeIt(string line, string expected)
    {
        var game = new Game();

        var isSetUp = Read(line).TrySetUp(game, chess960: false, out var problem);

        await Assert.That(isSetUp).IsFalse();
        await Assert.That(problem).IsEqualTo(expected);
        await Assert.That(Fen.Format(game)).IsEqualTo(AfterE4);
        await Assert.That(game.MoveCount).IsEqualTo(1);
    }

    [Test]
    public async Task TrySetUp_CalledTwice_GivesTheSameGame()
    {
        var game = new Game();
        var position = Read("position startpos moves e2e4");
        position.TrySetUp(game, chess960: false, out _);
        game.MakeUciMove("e7e5");

        var isSetUp = position.TrySetUp(game, chess960: false, out _);

        await Assert.That(isSetUp).IsTrue();
        await Assert.That(Fen.Format(game)).IsEqualTo(AfterE4);
        await Assert.That(game.MoveCount).IsEqualTo(1);
    }

    [Test]
    public async Task Constructor_NullStart_Throws()
    {
        await Assert.That(() => new UciCommand.Position(null!, [], chess960: false)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task TrySetUp_NullGame_Throws()
    {
        await Assert.That(() => Read("position startpos").TrySetUp(null!, chess960: false, out _)).Throws<ArgumentNullException>();
    }

    private static UciCommand.Position Read(string line) =>
        UciCommand.TryParse(line, out var command) && command is UciCommand.Position position
            ? position
            : throw new InvalidOperationException($"'{line}' holds no position command.");

    private static string MessageOfParsing(string fen)
    {
        try
        {
            Fen.Parse(fen);
        }
        catch (Exception exception)
        {
            return exception.Message;
        }

        throw new InvalidOperationException($"'{fen}' is a good FEN.");
    }
}
