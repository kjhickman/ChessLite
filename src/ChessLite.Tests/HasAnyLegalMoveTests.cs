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
    [Arguments(KnownFens.Initial, 3)]
    [Arguments(KnownFens.Kiwipete, 3)]
    [Arguments(KnownFens.CpwPosition3, 4)]
    [Arguments(KnownFens.CpwPosition4, 3)]
    [Arguments(KnownFens.CpwPosition5, 3)]
    [Arguments("8/8/8/2k5/2pP4/8/B7/4K3 b - d3 0 3", 4)]
    [Arguments("1R6/2N5/8/k7/pP6/K7/8/8 b - b3 0 1", 2)]
    public async Task HasAnyLegalMove_EveryPositionInPerftTree_MatchesWriteLegalMoves(string fen, int depth)
    {
        var game = new Game(Fen.Parse(fen));
        var mismatches = new List<string>();

        var positions = LegalMoveTree.VisitPositions(game, depth, legalMoves =>
        {
            var hasAnyLegalMove = game.HasAnyLegalMove();
            if (hasAnyLegalMove != legalMoves.Length > 0)
            {
                mismatches.Add($"{Fen.Format(game.Position)}: HasAnyLegalMove returned {hasAnyLegalMove} with {legalMoves.Length} legal moves");
            }
        });

        await Assert.That(positions).IsGreaterThan(0);
        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task HasAnyLegalMove_AfterWarmup_DoesNotAllocate()
    {
        var game = new Game(Fen.Parse(KnownFens.Kiwipete));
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
}
