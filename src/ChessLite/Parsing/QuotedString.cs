using System.Diagnostics.CodeAnalysis;

namespace ChessLite.Parsing;

internal static class QuotedString
{
    internal static bool TryRead(ReadOnlySpan<char> text, ref int index, [NotNullWhen(true)] out string? value)
    {
        if (!TryRead(text, ref index, out var escaped, out var escapes))
        {
            value = null;
            return false;
        }

        value = escapes == 0 ? new string(escaped) : Unescape(escaped, escapes);
        return true;
    }

    internal static bool TryRead(ReadOnlySpan<char> text, ref int index, out ReadOnlySpan<char> escaped, out int escapes)
    {
        escaped = default;
        escapes = 0;
        var start = index + 1;
        for (var i = start; i < text.Length; i++)
        {
            switch (text[i])
            {
                case '"':
                    escaped = text[start..i];
                    index = i + 1;
                    return true;
                case '\\' when IsEscape(text, i):
                    escapes++;
                    i++;
                    break;
                case '\n' or '\r':
                    return false;
            }
        }

        return false;
    }

    internal static int Unescape(ReadOnlySpan<char> escaped, Span<char> destination)
    {
        var written = 0;
        for (var i = 0; i < escaped.Length; i++)
        {
            if (escaped[i] == '\\' && IsEscape(escaped, i))
            {
                i++;
            }
            destination[written++] = escaped[i];
        }
        return written;
    }

    private static bool IsEscape(ReadOnlySpan<char> text, int backslash) =>
        backslash + 1 < text.Length && text[backslash + 1] is '\\' or '"';

    private static string Unescape(ReadOnlySpan<char> escaped, int escapes)
    {
        Span<char> buffer = escaped.Length - escapes <= 256
            ? stackalloc char[escaped.Length - escapes]
            : new char[escaped.Length - escapes];
        Unescape(escaped, buffer);
        return new string(buffer);
    }
}
