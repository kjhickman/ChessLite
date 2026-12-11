using System.Diagnostics.CodeAnalysis;

namespace ChessLite.Parsing;

internal static class QuotedString
{
    internal static bool TryRead(ReadOnlySpan<char> text, ref int index, [NotNullWhen(true)] out string? value)
    {
        value = null;
        var start = index + 1;
        var escapes = 0;
        for (var i = start; i < text.Length; i++)
        {
            switch (text[i])
            {
                case '"':
                    value = escapes == 0 ? new string(text[start..i]) : Unescape(text[start..i], escapes);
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

    private static bool IsEscape(ReadOnlySpan<char> text, int backslash) =>
        backslash + 1 < text.Length && text[backslash + 1] is '\\' or '"';

    private static string Unescape(ReadOnlySpan<char> escaped, int escapes)
    {
        Span<char> buffer = escaped.Length - escapes <= 256
            ? stackalloc char[escaped.Length - escapes]
            : new char[escaped.Length - escapes];
        var written = 0;
        for (var i = 0; i < escaped.Length; i++)
        {
            if (escaped[i] == '\\' && IsEscape(escaped, i))
            {
                i++;
            }
            buffer[written++] = escaped[i];
        }
        return new string(buffer);
    }
}
