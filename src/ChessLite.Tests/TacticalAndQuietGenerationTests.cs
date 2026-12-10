using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class TacticalAndQuietGenerationTests
{
    [Test]
    public async Task WriteLegalTacticalMoves_InitialPosition_ReturnsNoMoves()
    {
        var game = new Game();
        var moves = new Move[MoveGeneration.MaxLegalMoves];

        var count = game.WriteLegalTacticalMoves(moves);

        await Assert.That(count).IsEqualTo(0);
    }

    [Test]
    public async Task WriteLegalQuietMoves_InitialPosition_ReturnsEveryLegalMove()
    {
        var game = new Game();
        var moves = new Move[MoveGeneration.MaxLegalMoves];

        var count = game.WriteLegalQuietMoves(moves);

        await Assert.That(count).IsEqualTo(20);
    }

    [Test]
    public async Task WriteLegalTacticalMoves_QuietPromotion_ReturnsEveryUnderpromotion()
    {
        var game = new Game(Fen.Parse("8/P7/8/8/8/8/8/k6K w - - 0 1"));
        var moves = new Move[MoveGeneration.MaxLegalMoves];

        var count = game.WriteLegalTacticalMoves(moves);
        var promotions = moves.Take(count).Select(move => move.PromotedPieceType).Order().ToArray();
        var expected = new[]
        {
            PromotedPieceType.Queen,
            PromotedPieceType.Rook,
            PromotedPieceType.Bishop,
            PromotedPieceType.Knight,
        }.Order().ToArray();

        await Assert.That(promotions.SequenceEqual(expected)).IsTrue();
    }

    [Test]
    public async Task WriteLegalQuietMoves_QuietPromotion_OmitsPromotions()
    {
        var game = new Game(Fen.Parse("8/P7/8/8/8/8/8/k6K w - - 0 1"));
        var moves = new Move[MoveGeneration.MaxLegalMoves];

        var count = game.WriteLegalQuietMoves(moves);

        await Assert.That(count).IsEqualTo(3);
        await Assert.That(moves.Take(count).All(move => move.PromotedPieceType == PromotedPieceType.None)).IsTrue();
    }

    [Test]
    public async Task WriteLegalTacticalMoves_CapturingPromotion_ReturnsCapturesAndPushPromotions()
    {
        var game = new Game(Fen.Parse("1n5k/P7/8/8/8/8/8/7K w - - 0 1"));
        var moves = new Move[MoveGeneration.MaxLegalMoves];

        var count = game.WriteLegalTacticalMoves(moves);
        var captureCount = moves.Take(count).Count(move => move.IsCapture);

        await Assert.That(count).IsEqualTo(8);
        await Assert.That(captureCount).IsEqualTo(4);
    }

    [Test]
    public async Task WriteLegalQuietMoves_CastlingAvailable_ReturnsCastlingMoves()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/8/8/8/R3K2R w KQ - 0 1"));
        var moves = new Move[MoveGeneration.MaxLegalMoves];

        var count = game.WriteLegalQuietMoves(moves);

        await Assert.That(moves.Take(count).Count(move => move.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle)).IsEqualTo(2);
    }

    [Test]
    [Arguments(KnownFens.Initial, 3)]
    [Arguments(KnownFens.Kiwipete, 3)]
    [Arguments(KnownFens.CpwPosition3, 4)]
    [Arguments(KnownFens.CpwPosition4, 3)]
    [Arguments(KnownFens.CpwPosition5, 3)]
    [Arguments("8/8/8/2k5/2pP4/8/B7/4K3 b - d3 0 3", 4)]
    public async Task WriteLegalTacticalAndQuietMoves_EveryPositionInPerftTree_PartitionWriteLegalMoves(string fen, int depth)
    {
        var game = new Game(Fen.Parse(fen));
        var mismatches = new List<string>();

        var positions = LegalMoveTree.VisitPositions(game, depth, legalMoves =>
        {
            LegalMoveTree.CompareGeneratedMoves(
                game, legalMoves, IsTactical, moves => game.WriteLegalTacticalMoves(moves), "tactical", mismatches);
            LegalMoveTree.CompareGeneratedMoves(
                game, legalMoves, move => !IsTactical(move), moves => game.WriteLegalQuietMoves(moves), "quiet", mismatches);
        });

        await Assert.That(positions).IsGreaterThan(0);
        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task WriteLegalTacticalAndQuietMoves_AfterWarmup_DoesNotAllocate()
    {
        var game = new Game(Fen.Parse(KnownFens.Kiwipete));
        var moves = new Move[MoveGeneration.MaxLegalMoves];
        _ = game.WriteLegalTacticalMoves(moves);
        _ = game.WriteLegalQuietMoves(moves);

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            _ = game.WriteLegalTacticalMoves(moves);
            _ = game.WriteLegalQuietMoves(moves);
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsEqualTo(0);
    }

    private static bool IsTactical(Move move) => move.IsCapture || move.PromotedPieceType != PromotedPieceType.None;
}
