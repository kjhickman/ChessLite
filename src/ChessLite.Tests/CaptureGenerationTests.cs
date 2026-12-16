using ChessLite.Movement;
using ChessLite.Parsing;

namespace ChessLite.Tests;

public class CaptureGenerationTests
{
    [Test]
    public async Task WriteLegalCaptures_InitialPosition_ReturnsNoMoves()
    {
        var game = new Game();

        Span<Move> captures = stackalloc Move[Move.MaxLegalMoves];
        var count = game.Position.WriteLegalCaptures(captures);

        await Assert.That(count).IsEqualTo(0);
    }

    [Test]
    [Arguments(KnownFens.Kiwipete, 3)]
    [Arguments(KnownFens.CpwPosition3, 5)]
    [Arguments(KnownFens.CpwPosition4, 3)]
    [Arguments(KnownFens.CpwPosition5, 3)]
    [Arguments("8/8/8/2k5/2pP4/8/B7/4K3 b - d3 0 3", 4)]
    public async Task WriteLegalCaptures_EveryPositionInPerftTree_MatchesCapturesAmongLegalMoves(string fen, int depth)
    {
        var game = new Game(Fen.Parse(fen));
        var mismatches = new List<string>();

        var positions = LegalMoveTree.VisitPositions(game, depth, legalMoves => LegalMoveTree.CompareGeneratedMoves(
            game, legalMoves, move => move.IsCapture, moves => game.Position.WriteLegalCaptures(moves), "captures", mismatches));

        await Assert.That(positions).IsGreaterThan(0);
        await Assert.That(mismatches).IsEmpty();
    }
}
