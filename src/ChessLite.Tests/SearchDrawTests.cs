using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class SearchDrawTests
{
    private const string RepetitionFen = "4k1n1/8/8/8/8/8/8/1N2K3 w - - 10 1";
    private const string CheckAtFiftyMoveThresholdFen = "Q6k/8/8/8/8/8/8/K7 b - - 100 76";

    private static readonly Move[] RepetitionCycle =
    [
        Move.CreateQuiet(Square.b1, Square.d2, PieceType.WhiteKnight),
        Move.CreateQuiet(Square.g8, Square.f6, PieceType.BlackKnight),
        Move.CreateQuiet(Square.d2, Square.b1, PieceType.WhiteKnight),
        Move.CreateQuiet(Square.f6, Square.g8, PieceType.BlackKnight),
    ];

    [Test]
    public async Task IsSearchDraw_WhenStartingPosition_ReturnsFalse()
    {
        var game = new Game();

        await Assert.That(game.IsSearchDraw(plyFromRoot: 0)).IsFalse();
    }

    [Test]
    public async Task IsSearchDraw_WhenPositionRepeatsOnceAfterRoot_ReturnsTrue()
    {
        var game = new Game(Fen.Parse(RepetitionFen));

        foreach (var move in RepetitionCycle)
        {
            game.MakeMoveUnchecked(move);
        }
        game.MakeMoveUnchecked(RepetitionCycle[0]);

        await Assert.That(game.IsSearchDraw(plyFromRoot: 5)).IsTrue();
    }

    [Test]
    [Arguments(99, false)]
    [Arguments(100, true)]
    public async Task IsSearchDraw_AtFiftyMoveThreshold_ReturnsDrawFromOneHundredHalfmoves(int halfmoveClock, bool expected)
    {
        var game = new Game(Fen.Parse($"4k2r/8/8/8/8/8/8/R3K3 w - - {halfmoveClock} 51"));

        await Assert.That(game.IsSearchDraw(plyFromRoot: 0)).IsEqualTo(expected);
    }

    [Test]
    public async Task IsSearchDraw_WhenCheckmatedAtFiftyMoveThreshold_ReturnsFalse()
    {
        var game = new Game(Fen.Parse("7k/6Q1/6K1/8/8/8/8/8 b - - 100 76"));

        await Assert.That(game.IsSearchDraw(plyFromRoot: 0)).IsFalse();
    }

    [Test]
    public async Task IsSearchDraw_WhenInCheckWithLegalMovesAtFiftyMoveThreshold_ReturnsTrue()
    {
        var game = new Game(Fen.Parse(CheckAtFiftyMoveThresholdFen));

        await Assert.That(game.IsSearchDraw(plyFromRoot: 0)).IsTrue();
    }

    [Test]
    public async Task IsSearchDraw_WhenMaterialIsInsufficient_ReturnsTrue()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/8/8/8/4K3 w - - 0 1"));

        await Assert.That(game.IsSearchDraw(plyFromRoot: 0)).IsTrue();
    }

    [Test]
    public async Task IsSearchDraw_WhenNullMoveIsActive_AppliesFiftyMoveRule()
    {
        var game = new Game(Fen.Parse("4k2r/8/8/8/8/8/8/R3K3 w - - 100 51"));

        game.MakeNullMove();

        await Assert.That(game.IsSearchDraw(plyFromRoot: 1)).IsTrue();
    }

    [Test]
    public async Task IsSearchDraw_WhenMatchingPositionPrecedesNullMove_ReturnsFalse()
    {
        var game = new Game(Fen.Parse(RepetitionFen));
        game.MakeMoveUnchecked(RepetitionCycle[0]);

        game.MakeNullMove();
        game.MakeNullMove();

        await Assert.That(game.IsSearchDraw(plyFromRoot: 3)).IsFalse();
    }

    [Test]
    public async Task IsSearchDraw_WhenPlyFromRootIsInvalid_ThrowsArgumentOutOfRangeException()
    {
        var game = new Game();

        var negativeException = Assert.Throws<ArgumentOutOfRangeException>(
            () => game.IsSearchDraw(plyFromRoot: -1));
        var beyondHistoryException = Assert.Throws<ArgumentOutOfRangeException>(
            () => game.IsSearchDraw(plyFromRoot: 1));

        await Assert.That(negativeException).IsNotNull();
        await Assert.That(beyondHistoryException).IsNotNull();
    }

    [Test]
    public async Task IsSearchDraw_RepeatedQueriesDoNotAllocate()
    {
        var game = new Game(Fen.Parse(CheckAtFiftyMoveThresholdFen));
        _ = game.IsSearchDraw(plyFromRoot: 0);

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            _ = game.IsSearchDraw(plyFromRoot: 0);
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsEqualTo(0);
    }
}
