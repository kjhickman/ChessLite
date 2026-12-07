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
    [Arguments("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 3)]
    [Arguments("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3)]
    [Arguments("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 4)]
    [Arguments("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 3)]
    [Arguments("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8", 3)]
    [Arguments("8/8/8/2k5/2pP4/8/B7/4K3 b - d3 0 3", 4)]
    public async Task WriteLegalTacticalAndQuietMoves_EveryPositionInPerftTree_PartitionWriteLegalMoves(string fen, int depth)
    {
        var game = new Game(Fen.Parse(fen));
        var mismatches = new List<string>();

        var positions = Walk(game, depth, mismatches);

        await Assert.That(positions).IsGreaterThan(0);
        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task WriteLegalTacticalAndQuietMoves_AfterWarmup_DoesNotAllocate()
    {
        var game = new Game(Fen.Parse("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1"));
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

    private static int Walk(Game game, int depth, List<string> mismatches)
    {
        var moves = new Move[MoveGeneration.MaxLegalMoves];
        var tactical = new Move[MoveGeneration.MaxLegalMoves];
        var quiet = new Move[MoveGeneration.MaxLegalMoves];
        var moveCount = game.WriteLegalMoves(moves);
        var tacticalCount = game.WriteLegalTacticalMoves(tactical);
        var quietCount = game.WriteLegalQuietMoves(quiet);

        var expectedTactical = moves.Take(moveCount).Where(IsTactical).Select(m => m.ToString()).Order().ToArray();
        var expectedQuiet = moves.Take(moveCount).Where(m => !IsTactical(m)).Select(m => m.ToString()).Order().ToArray();
        var actualTactical = tactical.Take(tacticalCount).Select(m => m.ToString()).Order().ToArray();
        var actualQuiet = quiet.Take(quietCount).Select(m => m.ToString()).Order().ToArray();
        if (!expectedTactical.SequenceEqual(actualTactical) || !expectedQuiet.SequenceEqual(actualQuiet))
        {
            mismatches.Add($"{Fen.Format(game.Position)}: expected tactical [{string.Join(' ', expectedTactical)}] quiet [{string.Join(' ', expectedQuiet)}] "
                + $"got tactical [{string.Join(' ', actualTactical)}] quiet [{string.Join(' ', actualQuiet)}]");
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

    private static bool IsTactical(Move move) => move.IsCapture || move.PromotedPieceType != PromotedPieceType.None;
}
