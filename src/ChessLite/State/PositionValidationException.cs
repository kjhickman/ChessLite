namespace ChessLite.State;

/// <summary>
/// The exception thrown when a <see cref="PositionSetup"/> cannot be converted into a playable position.
/// </summary>
public sealed class PositionValidationException : Exception
{
    internal PositionValidationException(PositionValidationError errors)
        : base($"Invalid position setup: {errors}.")
    {
        Errors = errors;
    }

    /// <summary>Gets the structural errors found in the position setup.</summary>
    public PositionValidationError Errors { get; }
}
