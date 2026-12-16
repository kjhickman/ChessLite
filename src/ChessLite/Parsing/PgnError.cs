using ChessLite.State;

namespace ChessLite.Parsing;

internal readonly struct PgnError
{
    private readonly Kind _kind;
    private readonly string? _message;
    private readonly PositionValidationError _positionErrors;

    private PgnError(Kind kind, string? message, PositionValidationError positionErrors)
    {
        _kind = kind;
        _message = message;
        _positionErrors = positionErrors;
    }

    private enum Kind : byte
    {
        None,
        Syntax,
        NotSupported,
        InvalidPosition,
    }

    internal static PgnError Undescribed => new(Kind.Syntax, null, PositionValidationError.None);

    internal bool IsNone => _kind == Kind.None;

    internal static PgnError Syntax(string message) => new(Kind.Syntax, message, PositionValidationError.None);

    internal static PgnError NotSupported(string message) => new(Kind.NotSupported, message, PositionValidationError.None);

    internal static PgnError InvalidPosition(PositionValidationError errors) => new(Kind.InvalidPosition, null, errors);

    internal Exception ToException(string? paramName) => _kind switch
    {
        Kind.NotSupported => new NotSupportedException(_message),
        Kind.InvalidPosition => new PositionValidationException(_positionErrors),
        _ => new ArgumentException(_message, paramName),
    };
}
