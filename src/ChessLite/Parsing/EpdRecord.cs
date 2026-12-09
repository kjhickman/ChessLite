using System.Collections.ObjectModel;
using ChessLite.State;

namespace ChessLite.Parsing;

/// <summary>
/// Represents one parsed EPD line: a position and the operations that came with it.
/// </summary>
public sealed class EpdRecord
{
    internal EpdRecord(Position position, Dictionary<string, string>? operations)
    {
        Position = position;
        Operations = operations is null
            ? ReadOnlyDictionary<string, string>.Empty
            : new ReadOnlyDictionary<string, string>(operations);
    }

    /// <summary>
    /// Gets the position. Its halfmove clock comes from <c>hmvc</c> and its fullmove number from <c>fmvn</c>
    /// when present, from FEN clock fields when the line carries them, and otherwise 0 and 1.
    /// </summary>
    public Position Position { get; }

    /// <summary>
    /// Gets each opcode's operand text, keyed by opcode (case-sensitive). Operands are joined with a single space.
    /// A quoted operand appears without its quotes and with its escapes resolved, so <c>c0 "open";</c> gives
    /// <c>open</c>. An operation with no operands maps to an empty string. <c>hmvc</c> and <c>fmvn</c> are listed
    /// here as well as applied to <see cref="Position"/>.
    /// </summary>
    public IReadOnlyDictionary<string, string> Operations { get; }
}
