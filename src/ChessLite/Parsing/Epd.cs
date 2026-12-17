using System.Diagnostics.CodeAnalysis;

namespace ChessLite.Parsing;

/// <summary>
/// Provides methods to parse Extended Position Description (EPD) lines.
/// </summary>
/// <remarks>
/// An EPD line is FEN's first four fields followed by zero or more operations, each an opcode, its operands and a
/// <c>;</c>. The final <c>;</c> may be omitted. The <c>hmvc</c> and <c>fmvn</c> operations set the position's clocks.
/// A line that carries FEN clock fields in place of operations is also accepted, so every string
/// <see cref="Fen.Parse"/> accepts gives the same position here. A quoted operand reads <c>\\</c> as a backslash and
/// <c>\"</c> as a quote, and keeps any other backslash as written.
/// </remarks>
public static class Epd
{
    /// <summary>
    /// Creates an <see cref="EpdRecord"/> from an EPD line.
    /// </summary>
    /// <param name="epd">One EPD line.</param>
    /// <returns>The line's position and operations.</returns>
    /// <exception cref="FormatException">
    /// Thrown when the board fields or operations are invalid, an opcode repeats, or an <c>hmvc</c> or <c>fmvn</c>
    /// operand is not an <see cref="int"/> written only with the ASCII digits <c>0</c> to <c>9</c>. The message names
    /// the board field, clock, or operation that failed.
    /// </exception>
    /// <exception cref="PositionValidationException">Thrown when the parsed position is not structurally playable.</exception>
    public static EpdRecord Parse(ReadOnlySpan<char> epd)
    {
        if (!EpdParser.TryParse(epd, out var setup, out var operations, out var error))
        {
            throw new FormatException($"EPD '{epd.Trim()}' {FenParser.Describe(error)}.");
        }

        return new EpdRecord(setup.Build(), operations);
    }

    /// <summary>
    /// Attempts to parse an EPD line into an <see cref="EpdRecord"/>. Never throws.
    /// </summary>
    /// <param name="epd">One EPD line.</param>
    /// <param name="record">The parsed record if successful; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(ReadOnlySpan<char> epd, [NotNullWhen(true)] out EpdRecord? record)
    {
        if (!EpdParser.TryParse(epd, out var setup, out var operations, out _) || !setup.TryBuild(out var position, out _))
        {
            record = null;
            return false;
        }

        record = new EpdRecord(position, operations);
        return true;
    }
}
