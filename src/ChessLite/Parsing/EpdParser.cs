using System.Buffers;
using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;

namespace ChessLite.Parsing;

internal static class EpdParser
{
    private const int MaxStackOperandsLength = 256;

    private static readonly FrozenSet<string>.AlternateLookup<ReadOnlySpan<char>> CommonOpcodes =
        new[]
        {
            "acd", "acn", "acs", "am", "bm", "c0", "c1", "c2", "c3", "c4", "c5", "c6", "c7", "c8", "c9",
            "ce", "dm", "fmvn", "hmvc", "id", "noop", "pm", "pv", "sm",
        }.ToFrozenSet(StringComparer.Ordinal).GetAlternateLookup<ReadOnlySpan<char>>();

    internal static bool TryParse(
        ReadOnlySpan<char> epd,
        out PositionSetup setup,
        out Dictionary<string, string>? operations,
        out FenError error)
    {
        operations = null;
        if (!FenParser.TryParseBoard(epd.Trim(), out setup, out var rest, out error))
        {
            return false;
        }

        var afterBoard = rest.TrimStart();
        if (afterBoard.IsEmpty)
        {
            return true;
        }

        if (!char.IsAsciiLetter(afterBoard[0]))
        {
            return FenParser.TryParseClockFields(rest, ref setup, out error);
        }

        return TryParseOperations(afterBoard, ref setup, out operations, out error);
    }

    private static bool TryParseOperations(
        ReadOnlySpan<char> text,
        ref PositionSetup setup,
        [NotNullWhen(true)] out Dictionary<string, string>? operations,
        out FenError error)
    {
        operations = null;
        char[]? rented = null;
        Span<char> operands = text.Length <= MaxStackOperandsLength
            ? stackalloc char[MaxStackOperandsLength]
            : rented = ArrayPool<char>.Shared.Rent(text.Length);
        try
        {
            if (!TryScanOperations(text, operands, ref setup, out var count, out error))
            {
                return false;
            }

            operations = new Dictionary<string, string>(count, StringComparer.Ordinal);
            for (var index = 0; HasNextOperation(text, ref index);)
            {
                TryReadOperation(text, ref index, operands, out var opcode, out var length);
                if (!operations.TryAdd(GetOpcodeString(opcode), new string(operands[..length])))
                {
                    operations = null;
                    error = FenError.DuplicateOpcode;
                    return false;
                }
            }

            return true;
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<char>.Shared.Return(rented);
            }
        }
    }

    private static bool TryScanOperations(
        ReadOnlySpan<char> text,
        Span<char> operands,
        ref PositionSetup setup,
        out int count,
        out FenError error)
    {
        count = 0;
        for (var index = 0; HasNextOperation(text, ref index); count++)
        {
            if (!TryReadOperation(text, ref index, operands, out var opcode, out var length))
            {
                error = FenError.Operation;
                return false;
            }

            error = opcode switch
            {
                "hmvc" when !FenParser.TryParseClock(operands[..length], out setup.HalfmoveClock) => FenError.HalfmoveClock,
                "fmvn" when !FenParser.TryParseClock(operands[..length], out setup.FullmoveNumber) => FenError.FullmoveNumber,
                _ => FenError.None,
            };
            if (error != FenError.None)
            {
                return false;
            }
        }

        error = FenError.None;
        return true;
    }

    private static bool TryReadOperation(
        ReadOnlySpan<char> text,
        ref int index,
        Span<char> operands,
        out ReadOnlySpan<char> opcode,
        out int length)
    {
        opcode = default;
        length = 0;
        var start = index;
        if (!char.IsAsciiLetter(text[index]))
        {
            return false;
        }

        index++;
        while (index < text.Length && (char.IsAsciiLetterOrDigit(text[index]) || text[index] == '_'))
        {
            index++;
        }

        if (!IsOperandEnd(text, index))
        {
            return false;
        }

        opcode = text[start..index];
        while (true)
        {
            SkipWhitespace(text, ref index);
            if (index == text.Length)
            {
                return true;
            }
            if (text[index] == ';')
            {
                index++;
                return true;
            }

            if (length > 0)
            {
                operands[length++] = ' ';
            }

            if (text[index] == '"')
            {
                if (!QuotedString.TryRead(text, ref index, out var escaped, out _) || !IsOperandEnd(text, index))
                {
                    return false;
                }
                length += QuotedString.Unescape(escaped, operands[length..]);
                continue;
            }

            var operandStart = index;
            while (!IsOperandEnd(text, index))
            {
                index++;
            }
            text[operandStart..index].CopyTo(operands[length..]);
            length += index - operandStart;
        }
    }

    private static string GetOpcodeString(ReadOnlySpan<char> opcode) =>
        CommonOpcodes.TryGetValue(opcode, out var common) ? common : new string(opcode);

    private static bool HasNextOperation(ReadOnlySpan<char> text, ref int index)
    {
        SkipWhitespace(text, ref index);
        return index < text.Length;
    }

    private static bool IsOperandEnd(ReadOnlySpan<char> text, int index)
    {
        return index == text.Length || text[index] == ';' || char.IsWhiteSpace(text[index]);
    }

    private static void SkipWhitespace(ReadOnlySpan<char> text, ref int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }
    }
}
