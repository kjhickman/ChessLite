using ChessLite.Parsing;
using ChessLite.State;

namespace ChessLite.Tests;

public class ZobristTests
{
    // Pinned values: if these change, every stored hash and opening book keyed by them is invalidated.
    [Test]
    public async Task ZobristHash_StartingPosition_MatchesPinnedValue()
    {
        var position = new Position();

        await Assert.That(position.ZobristHash).IsEqualTo(0x6614D28EF8748825UL);
    }

    [Test]
    public async Task ZobristHash_CastlingRightsAndLegalEnPassant_MatchesPinnedValue()
    {
        var position = Fen.Parse("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3");

        await Assert.That(position.HasLegalEnPassant).IsTrue();
        await Assert.That(position.ZobristHash).IsEqualTo(0x27BB2555531144E4UL);
    }
}
