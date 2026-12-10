namespace ChessLite.Primitives;

/// <summary>
/// Represents the piece type a pawn can be promoted to.
/// </summary>
/// <remarks>Values match the white <see cref="PieceType"/> of the same piece.</remarks>
public enum PromotedPieceType : byte
{
    /// <summary>No promotion.</summary>
    None = 0,

    /// <summary>Promote to knight.</summary>
    Knight = PieceType.WhiteKnight,

    /// <summary>Promote to bishop.</summary>
    Bishop = PieceType.WhiteBishop,

    /// <summary>Promote to rook.</summary>
    Rook = PieceType.WhiteRook,

    /// <summary>Promote to queen.</summary>
    Queen = PieceType.WhiteQueen,
}
