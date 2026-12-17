namespace ChessLite.Parsing;

/// <summary>
/// Specifies the result recorded by a PGN game.
/// </summary>
public enum PgnResult
{
    /// <summary>The game has no recorded final result.</summary>
    Unknown,

    /// <summary>White won the game.</summary>
    WhiteWins,

    /// <summary>Black won the game.</summary>
    BlackWins,

    /// <summary>The game ended in a draw.</summary>
    Draw,
}

internal static class PgnResultCodec
{
    internal static bool TryParse(ReadOnlySpan<char> token, out PgnResult result)
    {
        result = token switch
        {
            "1-0" => PgnResult.WhiteWins,
            "0-1" => PgnResult.BlackWins,
            "1/2-1/2" => PgnResult.Draw,
            _ => PgnResult.Unknown,
        };
        return result != PgnResult.Unknown || token is "*";
    }

    internal static string Format(PgnResult result)
    {
        return result switch
        {
            PgnResult.Unknown => "*",
            PgnResult.WhiteWins => "1-0",
            PgnResult.BlackWins => "0-1",
            PgnResult.Draw => "1/2-1/2",
            _ => throw new ArgumentOutOfRangeException(nameof(result), result, "Invalid PGN result."),
        };
    }
}
