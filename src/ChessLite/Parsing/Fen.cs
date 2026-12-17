using System.Diagnostics.CodeAnalysis;

namespace ChessLite.Parsing;

/// <summary>
/// Provides methods to parse and write Forsyth-Edwards Notation (FEN).
/// </summary>
public static class Fen
{
    /// <summary>
    /// Creates a <see cref="Position"/> from a FEN (Forsyth-Edwards Notation) string.
    /// </summary>
    /// <param name="fen">The FEN string representing the chess position.</param>
    /// <returns>A new <see cref="Position"/> instance with the specified position.</returns>
    /// <exception cref="FormatException">
    /// Thrown when the FEN syntax is invalid. The message names the field that failed: piece placement, side to move,
    /// castling rights, en passant target, halfmove clock or fullmove number.
    /// </exception>
    /// <exception cref="PositionValidationException">Thrown when the parsed position is not structurally playable.</exception>
    /// <remarks>Reads <paramref name="fen"/> as <see cref="TryParseBuilder"/> describes.</remarks>
    public static Position Parse(ReadOnlySpan<char> fen)
    {
        if (!FenParser.TryParseSetup(fen, out var setup, out var error))
        {
            ThrowInvalidFen(fen, error);
        }

        return setup.Build();
    }

    /// <summary>
    /// Attempts to parse a FEN (Forsyth-Edwards Notation) string into a <see cref="Position"/>.
    /// </summary>
    /// <param name="fen">The FEN string representing the chess position.</param>
    /// <param name="position">The parsed position if successful, otherwise <c>null</c>.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise, <c>false</c>.</returns>
    /// <remarks>Reads <paramref name="fen"/> as <see cref="TryParseBuilder"/> describes.</remarks>
    public static bool TryParse(
        ReadOnlySpan<char> fen,
        [NotNullWhen(true)] out Position? position)
    {
        if (!FenParser.TryParseSetup(fen, out var setup, out _))
        {
            position = null;
            return false;
        }

        return setup.TryBuild(out position, out _);
    }

    /// <summary>
    /// Parses syntactically valid FEN into a position builder without requiring a playable position.
    /// </summary>
    /// <param name="fen">The FEN string to parse.</param>
    /// <returns>A builder holding the parsed position.</returns>
    /// <exception cref="FormatException">
    /// Thrown when the FEN syntax is invalid. The message names the field that failed, as for <see cref="Parse"/>.
    /// </exception>
    /// <remarks>Reads <paramref name="fen"/> as <see cref="TryParseBuilder"/> describes.</remarks>
    public static PositionBuilder ParseBuilder(ReadOnlySpan<char> fen)
    {
        if (!FenParser.TryParseSetup(fen, out var setup, out var error))
        {
            ThrowInvalidFen(fen, error);
        }

        return new PositionBuilder(in setup);
    }

    /// <summary>
    /// Attempts to parse FEN into a position builder without requiring a playable position.
    /// </summary>
    /// <param name="fen">The FEN string to parse.</param>
    /// <param name="builder">A builder holding the parsed position when successful; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the FEN syntax is valid; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Fields may be separated by any whitespace, and whitespace around the FEN is ignored. The halfmove clock and
    /// fullmove number may be left out, and default to 0 and 1. When present, each is an <see cref="int"/> written only
    /// with the ASCII digits <c>0</c> to <c>9</c>, so a sign such as <c>+3</c> or <c>-5</c> is invalid.
    /// </remarks>
    public static bool TryParseBuilder(
        ReadOnlySpan<char> fen,
        [NotNullWhen(true)] out PositionBuilder? builder)
    {
        return FenParser.TryParse(fen, out builder);
    }

    /// <summary>
    /// Formats the current position as a full FEN string.
    /// </summary>
    /// <param name="position">The position to serialize.</param>
    /// <returns>The FEN string describing the position.</returns>
    public static string Format(Position position)
    {
        return FenWriter.Format(position);
    }

    /// <summary>
    /// Formats the current game position as a full FEN string.
    /// </summary>
    /// <param name="game">The game containing the position to serialize.</param>
    /// <returns>The FEN string describing the position.</returns>
    public static string Format(Game game)
    {
        return FenWriter.Format(game);
    }

    [DoesNotReturn]
    private static void ThrowInvalidFen(ReadOnlySpan<char> fen, FenError error) =>
        throw new FormatException($"FEN '{fen.Trim()}' {FenParser.Describe(error)}.");
}
