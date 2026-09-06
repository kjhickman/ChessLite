using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class NullMoveRepetitionTests
{
    private const string RepetitionFen = "4k1n1/8/8/8/8/8/8/1N2K3 w - - 0 1";

    private static readonly Move[] RepetitionCycle =
    [
        Move.CreateQuiet(Square.b1, Square.d2, PieceType.WhiteKnight),
        Move.CreateQuiet(Square.g8, Square.f6, PieceType.BlackKnight),
        Move.CreateQuiet(Square.d2, Square.b1, PieceType.WhiteKnight),
        Move.CreateQuiet(Square.f6, Square.g8, PieceType.BlackKnight),
    ];

    private static readonly Move[] BlackToMoveRepetitionCycle =
    [
        Move.CreateQuiet(Square.g8, Square.f6, PieceType.BlackKnight),
        Move.CreateQuiet(Square.b1, Square.d2, PieceType.WhiteKnight),
        Move.CreateQuiet(Square.f6, Square.g8, PieceType.BlackKnight),
        Move.CreateQuiet(Square.d2, Square.b1, PieceType.WhiteKnight),
    ];

    [Test]
    public async Task GetDrawState_WhenNullMovesRepeatPosition_DoesNotReportRepetition()
    {
        var game = new Game(Fen.Parse(RepetitionFen));

        for (var i = 0; i < 4; i++)
        {
            game.MakeNullMove();
        }

        await Assert.That(game.GetDrawState()).IsEqualTo(GameState.Ongoing);
    }

    [Test]
    public async Task GetDrawState_WhenNullMoveIsUndone_RestoresGameRepetition()
    {
        var game = new Game(Fen.Parse(RepetitionFen));
        MakeCycles(game, cycleCount: 2);
        await Assert.That(game.GetDrawState()).IsEqualTo(GameState.DrawByRepetition);

        game.MakeNullMove();
        await Assert.That(game.GetDrawState()).IsEqualTo(GameState.Ongoing);

        game.UndoMove();
        await Assert.That(game.GetDrawState()).IsEqualTo(GameState.DrawByRepetition);
    }

    [Test]
    public async Task IsSearchRepetition_WhenPositionRepeatsAtRootOnce_ReturnsFalse()
    {
        var game = new Game(Fen.Parse(RepetitionFen));

        MakeCycles(game, cycleCount: 1);

        await Assert.That(game.IsSearchRepetition(plyFromRoot: 4)).IsFalse();
    }

    [Test]
    public async Task IsSearchRepetition_WhenPositionRepeatsStrictlyAfterRoot_ReturnsTrue()
    {
        var game = new Game(Fen.Parse(RepetitionFen));

        MakeCycles(game, cycleCount: 2);

        await Assert.That(game.IsSearchRepetition(plyFromRoot: 8)).IsTrue();
    }

    [Test]
    public async Task IsSearchRepetition_WhenPositionRepeatsTwiceAtOrBeforeRoot_ReturnsTrue()
    {
        var game = new Game(Fen.Parse(RepetitionFen));
        MakeCycles(game, cycleCount: 1);

        MakeCycles(game, cycleCount: 1);

        await Assert.That(game.IsSearchRepetition(plyFromRoot: 4)).IsTrue();
    }

    [Test]
    public async Task IsSearchRepetition_WhenMatchingPositionPrecedesNullMove_ReturnsFalse()
    {
        var game = new Game(Fen.Parse(RepetitionFen));

        game.MakeNullMove();
        game.MakeNullMove();

        await Assert.That(game.IsSearchRepetition(plyFromRoot: 2)).IsFalse();
    }

    [Test]
    public async Task IsSearchRepetition_WhenNestedNullMovesAreUndone_RestoresBoundary()
    {
        var game = new Game(Fen.Parse(RepetitionFen));
        MakeCycles(game, cycleCount: 2);

        game.MakeNullMove();
        game.MakeNullMove();
        game.UndoMove();
        game.UndoMove();

        await Assert.That(game.IsSearchRepetition(plyFromRoot: 8)).IsTrue();
    }

    [Test]
    public async Task IsSearchRepetition_WhenGameIsCloned_PreservesNullBoundary()
    {
        var game = new Game(Fen.Parse(RepetitionFen));
        game.MakeNullMove();
        MakeCycles(game, BlackToMoveRepetitionCycle, cycleCount: 2);

        var clone = game.Clone();

        await Assert.That(clone.IsSearchRepetition(plyFromRoot: 9)).IsTrue();
    }

    [Test]
    public async Task ResetPosition_AfterNullMove_ClearsNullBoundary()
    {
        var game = new Game(Fen.Parse(RepetitionFen));
        game.MakeNullMove();

        game.ResetPosition(Fen.Parse(RepetitionFen));
        MakeCycles(game, cycleCount: 2);

        await Assert.That(game.GetDrawState()).IsEqualTo(GameState.DrawByRepetition);
    }

    [Test]
    public async Task IsSearchRepetition_WhenPlyFromRootIsInvalid_ThrowsArgumentOutOfRangeException()
    {
        var game = new Game();

        var negativeException = Assert.Throws<ArgumentOutOfRangeException>(
            () => game.IsSearchRepetition(plyFromRoot: -1));
        var beyondHistoryException = Assert.Throws<ArgumentOutOfRangeException>(
            () => game.IsSearchRepetition(plyFromRoot: 1));

        await Assert.That(negativeException).IsNotNull();
        await Assert.That(beyondHistoryException).IsNotNull();
    }

    [Test]
    public async Task IsSearchRepetition_RepeatedQueriesDoNotAllocate()
    {
        var game = new Game(Fen.Parse(RepetitionFen), historyCapacity: 8);
        MakeCycles(game, cycleCount: 2);
        _ = game.IsSearchRepetition(plyFromRoot: 8);

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            _ = game.IsSearchRepetition(plyFromRoot: 8);
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsEqualTo(0);
    }

    private static void MakeCycles(Game game, int cycleCount)
    {
        MakeCycles(game, RepetitionCycle, cycleCount);
    }

    private static void MakeCycles(Game game, Move[] repetitionCycle, int cycleCount)
    {
        for (var cycle = 0; cycle < cycleCount; cycle++)
        {
            foreach (var move in repetitionCycle)
            {
                game.MakeMove(move);
            }
        }
    }
}
