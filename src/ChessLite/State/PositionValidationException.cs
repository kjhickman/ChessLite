namespace ChessLite.State;

/// <summary>
/// The exception thrown when a <see cref="PositionBuilder"/> cannot build a playable position.
/// </summary>
public sealed class PositionValidationException : Exception
{
    internal PositionValidationException(PositionValidationError errors)
        : base($"Invalid position: {errors}.")
    {
        Errors = errors;
    }

    /// <summary>Gets the structural errors found in the position builder.</summary>
    public PositionValidationError Errors { get; }
}
