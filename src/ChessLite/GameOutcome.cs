namespace ChessLite;

/// <summary>
/// Specifies a player's color.
/// </summary>
public enum PlayerColor
{
    /// <summary>The player with the white pieces.</summary>
    White,

    /// <summary>The player with the black pieces.</summary>
    Black,
}

/// <summary>
/// Specifies the rule that automatically ended a game.
/// </summary>
public enum GameTermination
{
    /// <summary>The side to move was checkmated.</summary>
    Checkmate,

    /// <summary>The side to move had no legal move and was not in check.</summary>
    Stalemate,

    /// <summary>Neither side had sufficient mating material.</summary>
    InsufficientMaterial,

    /// <summary>The same position occurred at least five times.</summary>
    FivefoldRepetition,

    /// <summary>At least 75 moves by each side elapsed without a pawn move or capture.</summary>
    SeventyFiveMoveRule,
}

/// <summary>
/// Describes the winner and termination reason of a completed game.
/// </summary>
public readonly record struct GameOutcome
{
    internal GameOutcome(PlayerColor? winner, GameTermination termination)
    {
        Winner = winner;
        Termination = termination;
    }

    /// <summary>Gets the winning player, or <see langword="null"/> when the game was drawn.</summary>
    public PlayerColor? Winner { get; }

    /// <summary>Gets the rule that ended the game.</summary>
    public GameTermination Termination { get; }

    /// <summary>Gets a value indicating whether the game ended in a draw.</summary>
    public bool IsDraw => Winner is null;
}
