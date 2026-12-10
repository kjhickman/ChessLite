namespace ChessLite.Parsing;

internal enum PgnTokenKind : byte
{
    End,
    UnclosedComment,
    BraceComment,
    LineComment,
    OpenBracket,
    VariationStart,
    VariationEnd,
    Nag,
    Symbol,
    Result,
}

internal readonly struct PgnToken
{
    internal PgnToken(PgnTokenKind kind, int start, int end, int bodyStart, int bodyEnd, PgnResult result = default)
    {
        Kind = kind;
        Start = start;
        End = end;
        BodyStart = bodyStart;
        BodyEnd = bodyEnd;
        Result = result;
    }

    internal PgnTokenKind Kind { get; }

    internal int Start { get; }

    internal int End { get; }

    internal int BodyStart { get; }

    internal int BodyEnd { get; }

    internal PgnResult Result { get; }

    internal ReadOnlySpan<char> Body(ReadOnlySpan<char> text) => text[BodyStart..BodyEnd];
}

internal enum PgnTagSectionStatus : byte
{
    Complete,
    EndOfText,
    UnclosedTag,
}

internal static class PgnLexer
{
    internal static PgnTagError InvalidTag => TagSyntaxError("Invalid PGN tag.");

    internal static PgnToken Next(ReadOnlySpan<char> text, ref int index)
    {
        SkipWhitespace(text, ref index);
        var start = index;
        if (start == text.Length)
        {
            return new PgnToken(PgnTokenKind.End, start, start, start, start);
        }

        switch (text[start])
        {
            case '{':
                return ReadBraceComment(text, ref index);
            case ';':
                return ReadLineComment(text, ref index);
            case '(':
                index++;
                return new PgnToken(PgnTokenKind.VariationStart, start, index, start, index);
            case ')':
                index++;
                return new PgnToken(PgnTokenKind.VariationEnd, start, index, start, index);
            case '[':
                index++;
                return new PgnToken(PgnTokenKind.OpenBracket, start, index, start, index);
            case '$':
                index++;
                while (index < text.Length && char.IsDigit(text[index]))
                {
                    index++;
                }

                return new PgnToken(PgnTokenKind.Nag, start, index, start, index);
            default:
                return ReadSymbol(text, ref index);
        }
    }

    internal static PgnTagSectionStatus ReadTagSection(
        ReadOnlySpan<char> text,
        ref int index,
        Dictionary<string, string> headers,
        ref PgnTagError firstError)
    {
        while (true)
        {
            SkipWhitespace(text, ref index);
            if (index == text.Length)
            {
                return PgnTagSectionStatus.EndOfText;
            }

            if (text[index] != '[')
            {
                return PgnTagSectionStatus.Complete;
            }

            var pairStart = index;
            var status = ReadTagPair(text, ref index, headers, out var error);
            if (status == TagPairStatus.Unclosed)
            {
                index = pairStart;
                return PgnTagSectionStatus.UnclosedTag;
            }

            if (firstError.IsNone)
            {
                firstError = error;
            }

            if (status == TagPairStatus.Malformed)
            {
                SkipToLineBreak(text, ref index);
            }
        }
    }

    internal static bool IsLineBreak(char character) => character is '\n' or '\r';

    private static TagPairStatus ReadTagPair(
        ReadOnlySpan<char> text,
        ref int index,
        Dictionary<string, string> headers,
        out PgnTagError error)
    {
        error = InvalidTag;
        index++;
        var nameStart = index;
        while (index < text.Length && !char.IsWhiteSpace(text[index]) && text[index] != ']')
        {
            index++;
        }

        var name = text[nameStart..index];
        if (name.IsEmpty)
        {
            return TagPairStatus.Malformed;
        }

        SkipWhitespace(text, ref index);
        if (index == text.Length)
        {
            return TagPairStatus.Unclosed;
        }

        if (text[index] != '"')
        {
            return TagPairStatus.Malformed;
        }

        var quoted = QuotedString.TryRead(text, ref index, out var value);
        if (value is null)
        {
            error = TagSyntaxError(quoted == QuotedStringStatus.InvalidEscape
                ? "Invalid PGN tag escape."
                : "Unterminated PGN tag.");
            return TagPairStatus.Malformed;
        }

        SkipWhitespace(text, ref index);
        if (index == text.Length)
        {
            return TagPairStatus.Unclosed;
        }

        if (text[index] != ']')
        {
            return TagPairStatus.Malformed;
        }

        index++;
        var tagName = PgnHeader.GetName(name);
        error = PgnHeader.Check(tagName, value);
        if (!headers.TryAdd(tagName, value) && error.IsNone)
        {
            error = TagSyntaxError($"Duplicate PGN tag '{tagName}'.");
        }

        return TagPairStatus.Read;
    }

    private static PgnTagError TagSyntaxError(string message) => new(message, "_pgn");

    private static void SkipWhitespace(ReadOnlySpan<char> text, ref int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }
    }

    private static void SkipToLineBreak(ReadOnlySpan<char> text, ref int index)
    {
        while (index < text.Length && !IsLineBreak(text[index]))
        {
            index++;
        }
    }

    private static PgnToken ReadBraceComment(ReadOnlySpan<char> text, ref int index)
    {
        var start = index;
        var bodyStart = start + 1;
        var closeOffset = text[bodyStart..].IndexOf('}');
        if (closeOffset < 0)
        {
            return new PgnToken(PgnTokenKind.UnclosedComment, start, start, start, start);
        }

        var bodyEnd = bodyStart + closeOffset;
        index = bodyEnd + 1;
        return new PgnToken(PgnTokenKind.BraceComment, start, index, bodyStart, bodyEnd);
    }

    private static PgnToken ReadLineComment(ReadOnlySpan<char> text, ref int index)
    {
        var start = index;
        var bodyStart = start + 1;
        var bodyEnd = bodyStart;
        while (bodyEnd < text.Length && !IsLineBreak(text[bodyEnd]))
        {
            bodyEnd++;
        }

        index = bodyEnd;
        return new PgnToken(PgnTokenKind.LineComment, start, index, bodyStart, bodyEnd);
    }

    private static PgnToken ReadSymbol(ReadOnlySpan<char> text, ref int index)
    {
        var start = index;
        while (index < text.Length && !EndsSymbol(text[index]))
        {
            index++;
        }

        return PgnResultCodec.TryParse(text[start..index], out var result)
            ? new PgnToken(PgnTokenKind.Result, start, index, start, index, result)
            : new PgnToken(PgnTokenKind.Symbol, start, index, start, index);
    }

    private static bool EndsSymbol(char character)
    {
        return char.IsWhiteSpace(character) || character is '{' or '(' or ')' or ';' or '$' or '[';
    }

    private enum TagPairStatus : byte
    {
        Read,
        Unclosed,
        Malformed,
    }
}
