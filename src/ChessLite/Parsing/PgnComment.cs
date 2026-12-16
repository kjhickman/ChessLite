using System.Diagnostics;
using System.Text;

namespace ChessLite.Parsing;

internal static class PgnComment
{
    internal static string MakeWritable(string comment)
    {
        var text = comment.AsSpan().Trim();
        if (!text.Contains('}') || !text.ContainsAny('\r', '\n'))
        {
            return Trimmed(comment, text);
        }

        StringBuilder? writable = null;
        var copied = 0;
        for (int start = 0, end; start < text.Length; start = end + 1)
        {
            end = FirstDivider(text, start, text.Length);
            var part = text[start..end];
            if (part.Contains('}') && part.ContainsAny('\r', '\n'))
            {
                writable ??= new StringBuilder(text.Length);
                writable.Append(text[copied..start]);
                writable.Append(part.ToString().Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' '));
                copied = end;
            }
        }

        if (writable is null)
        {
            return Trimmed(comment, text);
        }

        writable.Append(text[copied..]);
        return writable.ToString();
    }

    internal static int LastDivider(ReadOnlySpan<char> comment, int start, int end)
    {
        while (end > start)
        {
            var space = comment[start..end].LastIndexOf(' ');
            if (space < 0)
            {
                return -1;
            }

            end = start + space;
            if (IsDivider(comment, end))
            {
                return end;
            }
        }

        return -1;
    }

    internal static int FirstDivider(ReadOnlySpan<char> comment, int start, int end)
    {
        while (start < end)
        {
            var space = comment[start..end].IndexOf(' ');
            if (space < 0)
            {
                break;
            }

            start += space;
            if (IsDivider(comment, start))
            {
                return start;
            }

            start++;
        }

        return end;
    }

    private static bool IsDivider(ReadOnlySpan<char> comment, int index)
    {
        return comment[index] == ' '
            && index > 0
            && index < comment.Length - 1
            && !char.IsWhiteSpace(comment[index - 1])
            && !char.IsWhiteSpace(comment[index + 1]);
    }

    private static string Trimmed(string comment, ReadOnlySpan<char> text) =>
        text.Length == comment.Length ? comment : text.ToString();
}

internal enum PgnCommentStep : byte
{
    BreakLine,
    BraceComment,
    LineComment,
}

internal ref struct PgnCommentSplitter
{
    private const int MaxLineLength = PgnWriter.MaxLineLength;

    private readonly ReadOnlySpan<char> _comment;
    private int _cursor;
    private int _close;
    private int _braceEnd;
    private int _lineBreak;
    private int _lineEnd;

    internal PgnCommentSplitter(ReadOnlySpan<char> comment)
    {
        _comment = comment;
        var first = comment.IndexOfAny('}', '\r', '\n');
        if (first < 0)
        {
            _close = _braceEnd = _lineBreak = _lineEnd = comment.Length;
            return;
        }

        FindClose(first);
        FindLineBreak(first);
        HasLineBreak = _lineBreak < comment.Length;
    }

    internal readonly bool HasNext => _cursor < _comment.Length;

    internal bool HasLineBreak { get; }

    internal PgnCommentStep Next(int column, out ReadOnlySpan<char> body)
    {
        body = default;
        if (_cursor > _close)
        {
            FindClose(_cursor);
        }

        if (_cursor > _lineBreak)
        {
            FindLineBreak(_cursor);
        }

        if (_cursor == 0 && column > 0 && MovesWholeToNextLine(column))
        {
            return PgnCommentStep.BreakLine;
        }

        var braceSpan = _braceEnd > _cursor;
        var lineSpan = _close < _comment.Length && _lineEnd > _cursor;
        if (!braceSpan && !lineSpan)
        {
            throw new UnreachableException("A comment part holds both '}' and a line break.");
        }

        var open = column + (column > 0 ? 2 : 1);
        var braceFit = braceSpan ? FitBrace(open, overlong: false) : _cursor;
        var lineFit = lineSpan ? FitLine(open, overlong: false) : _cursor;
        if (braceFit == _cursor && lineFit == _cursor)
        {
            if (column > 0)
            {
                return PgnCommentStep.BreakLine;
            }

            braceFit = braceSpan ? FitBrace(open, overlong: true) : _cursor;
            lineFit = lineSpan ? FitLine(open, overlong: true) : _cursor;
        }

        var end = Math.Max(braceFit, lineFit);
        body = _comment[_cursor..end];
        _cursor = end + 1;
        return braceFit >= lineFit ? PgnCommentStep.BraceComment : PgnCommentStep.LineComment;
    }

    private readonly bool MovesWholeToNextLine(int column)
    {
        var newline = HasLineBreak ? _comment.IndexOf('\n') : -1;
        var whole = newline >= 0
            ? newline + 1
            : _comment.Length + (_close < _comment.Length ? 1 : 2);
        return whole <= MaxLineLength && column + 1 + whole > MaxLineLength;
    }

    private readonly int FitLine(int open, bool overlong)
    {
        var limit = _cursor + MaxLineLength - open + 1;
        if (_lineEnd < limit)
        {
            return _lineEnd;
        }

        var divider = PgnComment.LastDivider(_comment, _cursor, limit);
        if (divider >= 0)
        {
            return divider;
        }

        return overlong ? PgnComment.FirstDivider(_comment, limit, _lineEnd) : _cursor;
    }

    private readonly int FitBrace(int open, bool overlong)
    {
        var lineStart = _cursor;
        var column = open;
        while (true)
        {
            var limit = lineStart + MaxLineLength - column;
            if (HasLineBreak)
            {
                var searchEnd = Math.Min(_braceEnd, limit + 1);
                var newline = searchEnd > lineStart ? _comment[lineStart..searchEnd].IndexOf('\n') : -1;
                if (newline >= 0)
                {
                    lineStart += newline + 1;
                    column = 0;
                    continue;
                }
            }

            if (_braceEnd < limit)
            {
                return _braceEnd;
            }

            var divider = PgnComment.LastDivider(_comment, lineStart, limit);
            if (divider >= 0)
            {
                return divider;
            }

            return overlong || lineStart > _cursor
                ? PgnComment.FirstDivider(_comment, limit, _braceEnd)
                : _cursor;
        }
    }

    private void FindClose(int from)
    {
        var offset = _comment[from..].IndexOf('}');
        _close = offset < 0 ? _comment.Length : from + offset;
        _braceEnd = offset < 0
            ? _comment.Length
            : Math.Max(PgnComment.LastDivider(_comment, _cursor, _close), _cursor);
    }

    private void FindLineBreak(int from)
    {
        var offset = _comment[from..].IndexOfAny('\r', '\n');
        _lineBreak = offset < 0 ? _comment.Length : from + offset;
        _lineEnd = offset < 0
            ? _comment.Length
            : Math.Max(PgnComment.LastDivider(_comment, _cursor, _lineBreak), _cursor);
    }
}
