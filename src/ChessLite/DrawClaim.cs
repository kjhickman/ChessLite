namespace ChessLite;

/// <summary>
/// Specifies draw conditions that the side to move may claim.
/// </summary>
[Flags]
public enum DrawClaim
{
    /// <summary>No draw claim is available.</summary>
    None = 0,

    /// <summary>The same position has occurred at least three times.</summary>
    ThreefoldRepetition = 1,

    /// <summary>At least 50 moves by each side have elapsed without a pawn move or capture.</summary>
    FiftyMoveRule = 2,
}
