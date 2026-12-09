using System.Runtime.CompilerServices;

namespace ChessLite.Primitives;

/// <summary>
/// Represents the type of a chess piece, including its color.
/// </summary>
public enum PieceType
{
    /// <summary>No piece (empty square).</summary>
    None,

    /// <summary>White pawn.</summary>
    WhitePawn,

    /// <summary>White knight.</summary>
    WhiteKnight,

    /// <summary>White bishop.</summary>
    WhiteBishop,

    /// <summary>White rook.</summary>
    WhiteRook,

    /// <summary>White queen.</summary>
    WhiteQueen,

    /// <summary>White king.</summary>
    WhiteKing,

    /// <summary>Black pawn.</summary>
    BlackPawn,

    /// <summary>Black knight.</summary>
    BlackKnight,

    /// <summary>Black bishop.</summary>
    BlackBishop,

    /// <summary>Black rook.</summary>
    BlackRook,

    /// <summary>Black queen.</summary>
    BlackQueen,

    /// <summary>Black king.</summary>
    BlackKing,
}

/// <summary>
/// Provides extension methods for <see cref="PieceType"/>.
/// </summary>
public static class PieceTypeExtensions
{
    extension(PieceType piece)
    {
        /// <summary>
        /// Determines whether the piece belongs to white.
        /// </summary>
        /// <returns><c>true</c> for the six white pieces; otherwise, <c>false</c>, including for <see cref="PieceType.None"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsWhite() => piece is >= PieceType.WhitePawn and <= PieceType.WhiteKing;

        /// <summary>
        /// Determines whether the piece belongs to black.
        /// </summary>
        /// <returns><c>true</c> for the six black pieces; otherwise, <c>false</c>, including for <see cref="PieceType.None"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsBlack() => piece is >= PieceType.BlackPawn and <= PieceType.BlackKing;
    }
}
