using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class MoveTests
{
    [Test]
    public async Task CaptureSquare_WhiteEnPassant_ReturnsSquareBehindTarget()
    {
        var game = new Game(Fen.Parse("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1"));

        var found = game.TryGetLegalMove(Square.e5, Square.d6, PromotedPieceType.None, out var move);

        await Assert.That(found).IsTrue();
        await Assert.That(move.CaptureSquare).IsEqualTo(Square.d5);
    }

    [Test]
    public async Task CaptureSquare_BlackEnPassant_ReturnsSquareBehindTarget()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/3Pp3/8/8/4K3 b - d3 0 1"));

        var found = game.TryGetLegalMove(Square.e4, Square.d3, PromotedPieceType.None, out var move);

        await Assert.That(found).IsTrue();
        await Assert.That(move.CaptureSquare).IsEqualTo(Square.d4);
    }

    [Test]
    public async Task CaptureSquare_OrdinaryCapture_ReturnsTargetSquare()
    {
        var game = new Game(Fen.Parse("r1bqkbnr/pppp1ppp/2n5/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 2 3"));

        var found = game.TryGetLegalMove(Square.f3, Square.e5, PromotedPieceType.None, out var move);

        await Assert.That(found).IsTrue();
        await Assert.That(move.CaptureSquare).IsEqualTo(Square.e5);
    }
}
