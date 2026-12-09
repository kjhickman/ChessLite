namespace ChessLite.Parsing;

internal enum QuotedStringStatus : byte
{
    Read,
    Unterminated,
    InvalidEscape,
}

internal static class QuotedString
{
    internal static QuotedStringStatus TryRead(ReadOnlySpan<char> text, ref int index, out string? value)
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
                    return QuotedStringStatus.Read;
                case '\\':
                    if (i + 1 == text.Length)
                    {
                        return QuotedStringStatus.Unterminated;
                    }
                    if (text[i + 1] is not ('\\' or '"'))
                    {
                        return QuotedStringStatus.InvalidEscape;
                    }
                    escapes++;
                    i++;
                    break;
                case '\n' or '\r':
                    return QuotedStringStatus.Unterminated;
            }
        }

        return QuotedStringStatus.Unterminated;
    }

    private static string Unescape(ReadOnlySpan<char> escaped, int escapes)
    {
        Span<char> buffer = escaped.Length - escapes <= 256
            ? stackalloc char[escaped.Length - escapes]
            : new char[escaped.Length - escapes];
        var written = 0;
        for (var i = 0; i < escaped.Length; i++)
        {
            if (escaped[i] == '\\')
            {
                i++;
            }
            buffer[written++] = escaped[i];
        }
        return new string(buffer);
    }
}
