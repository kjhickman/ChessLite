using ChessLite.Movement;
using ChessLite.Parsing;

namespace ChessLite.Tests;

public class CaptureGenerationTests
{
    [Test]
    public async Task WriteLegalCaptures_InitialPosition_ReturnsNoMoves()
    {
        var game = new Game();

        Span<Move> captures = stackalloc Move[218];
        var count = game.WriteLegalCaptures(captures);

        await Assert.That(count).IsEqualTo(0);
    }

    [Test]
    [Arguments("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 3)]
    [Arguments("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 5)]
    [Arguments("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1", 3)]
    [Arguments("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8", 3)]
    [Arguments("8/8/8/2k5/2pP4/8/B7/4K3 b - d3 0 3", 4)]
    public async Task WriteLegalCaptures_EveryPositionInPerftTree_MatchesCapturesAmongLegalMoves(string fen, int depth)
    {
        var game = new Game(Fen.Parse(fen));
        var mismatches = new List<string>();

        var positions = Walk(game, depth, mismatches);

        await Assert.That(positions).IsGreaterThan(0);
        await Assert.That(mismatches).IsEmpty();
    }

    private static int Walk(Game game, int depth, List<string> mismatches)
    {
        var moves = new Move[218];
        var captures = new Move[218];
        var moveCount = game.WriteLegalMoves(moves);
        var captureCount = game.WriteLegalCaptures(captures);

        var expected = moves.Take(moveCount).Where(m => m.IsCapture).Select(m => m.ToString()).Order().ToArray();
        var actual = captures.Take(captureCount).Select(m => m.ToString()).Order().ToArray();
        if (!expected.SequenceEqual(actual))
        {
            mismatches.Add($"{Fen.Format(game.Position)}: expected [{string.Join(' ', expected)}] got [{string.Join(' ', actual)}]");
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
