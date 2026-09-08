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
        if (token.Equals("1-0", StringComparison.Ordinal))
        {
            result = PgnResult.WhiteWins;
            return true;
        }
        if (token.Equals("0-1", StringComparison.Ordinal))
        {
            result = PgnResult.BlackWins;
            return true;
        }
        if (token.Equals("1/2-1/2", StringComparison.Ordinal))
        {
            result = PgnResult.Draw;
            return true;
        }
        if (token.Equals("*", StringComparison.Ordinal))
        {
            result = PgnResult.Unknown;
            return true;
        }

        result = default;
        return false;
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
