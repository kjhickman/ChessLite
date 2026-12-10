using System.Runtime.CompilerServices;

namespace ChessLite.Primitives;

internal enum PieceKind
{
    Pawn = PieceType.WhitePawn,
    Knight = PieceType.WhiteKnight,
    Bishop = PieceType.WhiteBishop,
    Rook = PieceType.WhiteRook,
    Queen = PieceType.WhiteQueen,
    King = PieceType.WhiteKing,
}

internal static class PieceKindExtensions
{
    private const int KindsPerColor = 6;

    extension(PieceType)
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static PieceType Of(PlayerColor color, PieceKind kind) =>
            (PieceType)((int)kind + KindsPerColor * ((int)color & 1));
    }
}
