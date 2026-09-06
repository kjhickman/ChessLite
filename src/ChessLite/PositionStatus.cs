namespace ChessLite;

/// <summary>
/// Describes facts that depend only on the current chess position.
/// </summary>
public readonly record struct PositionStatus
{
    internal PositionStatus(bool isInCheck, bool hasLegalMoves, bool hasInsufficientMaterial)
    {
        IsInCheck = isInCheck;
        HasLegalMoves = hasLegalMoves;
        HasInsufficientMaterial = hasInsufficientMaterial;
    }

    /// <summary>Gets a value indicating whether the side to move is in check.</summary>
    public bool IsInCheck { get; }

    /// <summary>Gets a value indicating whether the side to move has at least one legal move.</summary>
    public bool HasLegalMoves { get; }

    /// <summary>Gets a value indicating whether the side to move is checkmated.</summary>
    public bool IsCheckmate => IsInCheck && !HasLegalMoves;

    /// <summary>Gets a value indicating whether the position is stalemate.</summary>
    public bool IsStalemate => !IsInCheck && !HasLegalMoves;

    /// <summary>Gets a value indicating whether neither side has sufficient mating material.</summary>
    public bool HasInsufficientMaterial { get; }
}
