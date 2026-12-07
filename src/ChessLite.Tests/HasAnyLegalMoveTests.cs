using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class HasAnyLegalMoveTests
{
    [Test]
    public async Task HasAnyLegalMove_InitialPosition_ReturnsTrue()
    {
        var game = new Game();

        await Assert.That(game.HasAnyLegalMove()).IsTrue();
    }

    [Test]
    public async Task HasAnyLegalMove_Checkmate_ReturnsFalse()
    {
        var game = new Game(Fen.Parse("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1"));

        await Assert.That(game.HasAnyLegalMove()).IsFalse();
    }

    [Test]
    public async Task HasAnyLegalMove_Stalemate_ReturnsFalse()
    {
        var game = new Game(Fen.Parse("k7/8/1Q6/8/8/8/8/7K b - - 0 1"));

        await Assert.That(game.HasAnyLegalMove()).IsFalse();
    }

    [Test]
    public async Task HasAnyLegalMove_PositionCheckmate_ReturnsFalse()
    {
        var position = Fen.Parse("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1");

        await Assert.That(position.HasAnyLegalMove()).IsFalse();
    }

    [Test]
    public async Task HasAnyLegalMove_DoubleCheckWithKingEscape_ReturnsTrue()
    {
        var game = new Game(Fen.Parse("4k3/8/3N4/8/8/8/8/4R2K b - - 0 1"));

        await Assert.That(game.HasAnyLegalMove()).IsTrue();
    }

    [Test]
    public async Task HasAnyLegalMove_DoubleCheckWithoutKingEscape_ReturnsFalse()
    {
        var game = new Game(Fen.Parse("5R1k/6Q1/5K2/8/8/8/8/8 b - - 0 1"));

        await Assert.That(game.HasAnyLegalMove()).IsFalse();
    }

    [Test]
    public async Task HasAnyLegalMove_OnlyEnPassantResolvesCheck_ReturnsTrue()
    {
        var game = new Game(Fen.Parse("1R6/2N5/8/k7/pP6/K7/8/8 b - b3 0 1"));

        var moves = new Move[MoveGeneration.MaxLegalMoves];
        var count = game.WriteLegalMoves(moves);

        await Assert.That(game.HasAnyLegalMove()).IsTrue();
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(moves[0].SpecialMoveType).IsEqualTo(SpecialMoveType.EnPassant);
    }

    [Test]
    [Arguments("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 3)]
    [Arguments("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3)]
    [Arguments("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 4)]
    [Arguments("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 3)]
    [Arguments("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8", 3)]
    [Arguments("8/8/8/2k5/2pP4/8/B7/4K3 b - d3 0 3", 4)]
    [Arguments("1R6/2N5/8/k7/pP6/K7/8/8 b - b3 0 1", 2)]
    public async Task HasAnyLegalMove_EveryPositionInPerftTree_MatchesWriteLegalMoves(string fen, int depth)
    {
        var game = new Game(Fen.Parse(fen));
        var mismatches = new List<string>();

        var positions = Walk(game, depth, mismatches);

        await Assert.That(positions).IsGreaterThan(0);
        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task HasAnyLegalMove_AfterWarmup_DoesNotAllocate()
    {
        var game = new Game(Fen.Parse("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1"));
        _ = game.HasAnyLegalMove();

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var positionsWithMoves = 0;
        for (var i = 0; i < 1_000; i++)
        {
            if (game.HasAnyLegalMove())
            {
                positionsWithMoves++;
            }
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(positionsWithMoves).IsEqualTo(1_000);
    }

    private static int Walk(Game game, int depth, List<string> mismatches)
    {
        var moves = new Move[MoveGeneration.MaxLegalMoves];
        var moveCount = game.WriteLegalMoves(moves);
        var hasAnyLegalMove = game.HasAnyLegalMove();
        if (hasAnyLegalMove != moveCount > 0)
        {
            mismatches.Add($"{Fen.Format(game.Position)}: HasAnyLegalMove returned {hasAnyLegalMove} with {moveCount} legal moves");
        }

        if (depth == 0)
        {
            return 1;
        }

        var positions = 1;
        for (var i = 0; i < moveCount; i++)
        {
            game.MakeMoveUnchecked(moves[i]);
            positions += Walk(game, depth - 1, mismatches);
            game.UndoMove();
        }

        return positions;
    }
}
