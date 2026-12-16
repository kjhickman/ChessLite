using System.Diagnostics.CodeAnalysis;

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
    internal static PgnError InvalidTag(ReadOnlySpan<char> text, int pairStart)
    {
        var line = text[pairStart..];
        var lineEnd = line.IndexOfAny('\n', '\r');
        return PgnError.Syntax($"Invalid PGN tag '{(lineEnd < 0 ? line : line[..lineEnd])}'.");
    }

    internal static PgnToken Next(ReadOnlySpan<char> text, ref int index, bool skipEscapeLines)
    {
        SkipWhitespaceAndEscapeLines(text, ref index, skipEscapeLines);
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
                while (index < text.Length && !EndsSymbol(text[index]))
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
        ref Dictionary<string, string>? headers,
        ref PgnError firstError,
        bool skipEscapeLines)
    {
        while (true)
        {
            SkipWhitespaceAndEscapeLines(text, ref index, skipEscapeLines);
            if (index == text.Length)
            {
                return PgnTagSectionStatus.EndOfText;
            }

            if (text[index] != '[')
            {
                return PgnTagSectionStatus.Complete;
            }

            var pairStart = index;
            var status = ReadTagPair(text, ref index, ref headers, skipEscapeLines, out var error);
            if (status == TagPairStatus.Unclosed)
            {
                index = pairStart;
                return PgnTagSectionStatus.UnclosedTag;
            }

            if (status == TagPairStatus.Malformed)
            {
                error = InvalidTag(text, pairStart);
                SkipToLineBreak(text, ref index);
            }

            if (firstError.IsNone)
            {
                firstError = error;
            }
        }
    }

    internal static bool IsLineBreak(char character) => character is '\n' or '\r';

    internal static bool IsEscapeLine(ReadOnlySpan<char> text, int index) =>
        index < text.Length && text[index] == '%' && (index == 0 || IsLineBreak(text[index - 1]));

    private static TagPairStatus ReadTagPair(
        ReadOnlySpan<char> text,
        ref int index,
        ref Dictionary<string, string>? headers,
        bool skipEscapeLines,
        out PgnError error)
    {
        error = default;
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

        SkipWhitespaceAndEscapeLines(text, ref index, skipEscapeLines);
        if (index == text.Length)
        {
            return TagPairStatus.Unclosed;
        }

        if (text[index] != '"')
        {
            return TagPairStatus.Malformed;
        }

        if (!TryReadTagValue(text, ref index, out var value))
        {
            return TagPairStatus.Malformed;
        }

        SkipWhitespaceAndEscapeLines(text, ref index, skipEscapeLines);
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
        headers ??= new Dictionary<string, string>(StringComparer.Ordinal);
        if (!headers.TryAdd(tagName, value) && error.IsNone)
        {
            error = PgnError.Syntax($"Duplicate PGN tag '{tagName}'.");
        }

        return TagPairStatus.Read;
    }

    private static bool TryReadTagValue(ReadOnlySpan<char> text, ref int index, [NotNullWhen(true)] out string? value)
    {
        var body = text[(index + 1)..];
        var close = body.IndexOfAny('"', '\n', '\r');
        value = close >= 0 && body[close] == '"' ? PgnHeader.GetCommonValue(body[..close]) : null;
        if (value is null)
        {
            return QuotedString.TryRead(text, ref index, out value);
        }

        index += close + 2;
        return true;
    }

    private static void SkipWhitespaceAndEscapeLines(ReadOnlySpan<char> text, ref int index, bool skipEscapeLines)
    {
        while (index < text.Length)
        {
            if (char.IsWhiteSpace(text[index]))
            {
                index++;
            }
            else if (skipEscapeLines && IsEscapeLine(text, index))
            {
                SkipToLineBreak(text, ref index);
            }
            else
            {
                break;
            }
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
