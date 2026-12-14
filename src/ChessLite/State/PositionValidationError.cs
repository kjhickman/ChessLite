namespace ChessLite.State;

/// <summary>
/// Specifies structural problems that prevent a <see cref="PositionBuilder"/> from building a playable position.
/// </summary>
[Flags]
public enum PositionValidationError
{
    /// <summary>No validation errors were found.</summary>
    None = 0,

    /// <summary>The builder does not contain a white king.</summary>
    MissingWhiteKing = 1 << 0,

    /// <summary>The builder does not contain a black king.</summary>
    MissingBlackKing = 1 << 1,

    /// <summary>The builder contains more than one white king.</summary>
    MultipleWhiteKings = 1 << 2,

    /// <summary>The builder contains more than one black king.</summary>
    MultipleBlackKings = 1 << 3,

    /// <summary>At least one square contains more than one piece.</summary>
    OverlappingPieces = 1 << 4,

    /// <summary>At least one pawn is on the first or eighth rank.</summary>
    PawnsOnBackRank = 1 << 5,

    /// <summary>The castling rights contain unknown flags or do not match the king and rook placement.</summary>
    InvalidCastlingRights = 1 << 6,

    /// <summary>The en passant target is inconsistent with the side to move and board placement.</summary>
    InvalidEnPassantTarget = 1 << 7,

    /// <summary>The halfmove clock is negative.</summary>
    InvalidHalfmoveClock = 1 << 8,

    /// <summary>The fullmove number is less than one.</summary>
    InvalidFullmoveNumber = 1 << 9,

    /// <summary>The piece counts exceed the material limits of a playable chess position.</summary>
    InvalidPieceCounts = 1 << 10,

    /// <summary>The position produces more legal moves than the supported move-buffer limit.</summary>
    TooManyLegalMoves = 1 << 11,
}
