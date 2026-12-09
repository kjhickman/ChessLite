using ChessLite.Primitives;

namespace ChessLite.Tests;

public class PieceTypeTests
{
    [Test]
    [Arguments(PieceType.None, false, false)]
    [Arguments(PieceType.WhitePawn, true, false)]
    [Arguments(PieceType.WhiteKnight, true, false)]
    [Arguments(PieceType.WhiteBishop, true, false)]
    [Arguments(PieceType.WhiteRook, true, false)]
    [Arguments(PieceType.WhiteQueen, true, false)]
    [Arguments(PieceType.WhiteKing, true, false)]
    [Arguments(PieceType.BlackPawn, false, true)]
    [Arguments(PieceType.BlackKnight, false, true)]
    [Arguments(PieceType.BlackBishop, false, true)]
    [Arguments(PieceType.BlackRook, false, true)]
    [Arguments(PieceType.BlackQueen, false, true)]
    [Arguments(PieceType.BlackKing, false, true)]
    public async Task IsWhiteAndIsBlack_EachPieceType_ReturnsOwningSide(PieceType piece, bool isWhite, bool isBlack)
    {
        await Assert.That(piece.IsWhite()).IsEqualTo(isWhite);
        await Assert.That(piece.IsBlack()).IsEqualTo(isBlack);
    }
}
