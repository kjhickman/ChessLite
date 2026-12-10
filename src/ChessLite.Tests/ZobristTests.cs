using ChessLite.Parsing;
using ChessLite.Primitives;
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

    [Test]
    public async Task ZobristHash_BlackToMoveWithPartialCastlingRights_MatchesPinnedValue()
    {
        var position = Fen.Parse("r3k2r/8/8/8/8/8/8/R3K2R b Kq - 0 1");

        await Assert.That(position.ZobristHash).IsEqualTo(0x00AC917A9A81E5BDUL);
    }

    [Test]
    public async Task ZobristHash_SameRightsWithDifferentCastlingRook_Differs()
    {
        const string fen = "4k3/8/8/8/8/8/8/4K1RR w - - 0 1";
        var outerRook = Chess960.BuildPosition(fen, Square.h1);
        var innerRook = Chess960.BuildPosition(fen, Square.g1);

        await Assert.That(innerRook.CastlingRights).IsEqualTo(outerRook.CastlingRights);
        await Assert.That(innerRook.ZobristHash).IsNotEqualTo(outerRook.ZobristHash);
    }

    [Test]
    public async Task ZobristHash_CastlingRookOnItsStandardSquare_MatchesTheOrthodoxHash()
    {
        const string fen = "4k3/8/8/8/8/8/8/4K1RR w - - 0 1";
        var orthodox = Fen.Parse("4k3/8/8/8/8/8/8/4K1RR w K - 0 1");

        var position = Chess960.BuildPosition(fen, Square.h1);

        await Assert.That(position.ZobristHash).IsEqualTo(orthodox.ZobristHash);
    }
}
