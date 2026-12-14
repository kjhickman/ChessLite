using System.Diagnostics.CodeAnalysis;
using System.Text;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class EpdParser
{
    internal static bool TryParse(
        ReadOnlySpan<char> epd,
        [NotNullWhen(true)] out PositionBuilder? builder,
        out Dictionary<string, string>? operations)
    {
        operations = null;
        if (!FenParser.TryParseBoard(epd.Trim(), out builder, out var rest))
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
            if (!FenParser.TryParseClockFields(rest, builder))
            {
                builder = null;
                return false;
            }
            return true;
        }

        operations = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!TryParseOperations(afterBoard, operations) || !TryApplyClocks(operations, builder))
        {
            builder = null;
            operations = null;
            return false;
        }
        return true;
    }

    private static bool TryParseOperations(ReadOnlySpan<char> text, Dictionary<string, string> operations)
    {
        var index = 0;
        var operands = new StringBuilder();
        while (true)
        {
            SkipWhitespace(text, ref index);
            if (index == text.Length)
            {
                return true;
            }

            if (!TryReadOpcode(text, ref index, out var opcode))
            {
                return false;
            }

            operands.Clear();
            while (true)
            {
                SkipWhitespace(text, ref index);
                if (index == text.Length)
                {
                    break;
                }
                if (text[index] == ';')
                {
                    index++;
                    break;
                }

                if (operands.Length > 0)
                {
                    operands.Append(' ');
                }

                if (text[index] == '"')
                {
                    if (!QuotedString.TryRead(text, ref index, out var quoted) || !IsOperandEnd(text, index))
                    {
                        return false;
                    }
                    operands.Append(quoted);
                    continue;
                }

                var start = index;
                while (!IsOperandEnd(text, index))
                {
                    index++;
                }
                operands.Append(text[start..index]);
            }

            if (!operations.TryAdd(opcode, operands.ToString()))
            {
                return false;
            }
        }
    }

    private static bool TryReadOpcode(ReadOnlySpan<char> text, ref int index, [NotNullWhen(true)] out string? opcode)
    {
        opcode = null;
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

        opcode = new string(text[start..index]);
        return true;
    }

    private static bool TryApplyClocks(Dictionary<string, string> operations, PositionBuilder builder)
    {
        var halfmoveClock = builder.HalfmoveClock;
        var fullmoveNumber = builder.FullmoveNumber;
        if (!TryReadClock(operations, "hmvc", ref halfmoveClock)
            || !TryReadClock(operations, "fmvn", ref fullmoveNumber))
        {
            return false;
        }

        builder.SetHalfmoveClock(halfmoveClock).SetFullmoveNumber(fullmoveNumber);
        return true;
    }

    private static bool TryReadClock(Dictionary<string, string> operations, string opcode, ref int clock)
    {
        return !operations.TryGetValue(opcode, out var text) || FenParser.TryParseClock(text, out clock);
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
