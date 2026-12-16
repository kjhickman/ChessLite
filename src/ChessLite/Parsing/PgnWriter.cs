using System.Text;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class PgnWriter
{
    internal const int MaxLineLength = 79;

    private static readonly (string Name, string UnknownTag)[] SevenTagRoster =
    [
        ("Event", "[Event \"?\"]\n"),
        ("Site", "[Site \"?\"]\n"),
        ("Date", "[Date \"????.??.??\"]\n"),
        ("Round", "[Round \"?\"]\n"),
        ("White", "[White \"?\"]\n"),
        ("Black", "[Black \"?\"]\n"),
    ];

    private const int MaxCachedCapacity = 16 * 1024;

    [ThreadStatic]
    private static StringBuilder? t_builder;

    [ThreadStatic]
    private static Position? t_position;

    internal static string Format(PgnRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        var builder = (t_builder ??= new StringBuilder(256)).Clear();
        AppendHeaders(builder, record);
        AppendMovetext(builder, record, PgnResultCodec.Format(record.Result));
        var pgn = builder.ToString();
        if (builder.Capacity > MaxCachedCapacity)
        {
            t_builder = null;
        }

        return pgn;
    }

    private static void AppendHeaders(StringBuilder builder, PgnRecord record)
    {
        var supplementalCount = record.Headers.Count - 1;
        foreach (var (name, unknownTag) in SevenTagRoster)
        {
            if (record.Headers.TryGetValue(name, out var value))
            {
                AppendHeader(builder, name, value);
                supplementalCount--;
            }
            else
            {
                builder.Append(unknownTag);
            }
        }

        AppendHeader(builder, "Result", record.Headers["Result"]);

        IEnumerable<KeyValuePair<string, string>> headers = record.Headers;
        if (supplementalCount > 1)
        {
            headers = headers.OrderBy(static header => header.Key, StringComparer.Ordinal);
        }

        foreach (var header in headers)
        {
            if (IsRosterTag(header.Key))
            {
                continue;
            }

            AppendHeader(builder, header.Key, header.Value);
        }

        builder.Append('\n');
    }

    private static void AppendHeader(StringBuilder builder, string name, string value)
    {
        builder.Append('[');
        builder.Append(name);
        builder.Append(" \"");
        foreach (var character in value)
        {
            if (character is '\\' or '"')
            {
                builder.Append('\\');
            }

            builder.Append(character);
        }
        builder.Append("\"]\n");
    }

    private static bool IsRosterTag(string name)
    {
        return name is "Event" or "Site" or "Date" or "Round" or "White" or "Black" or "Result";
    }

    private static void AppendMovetext(StringBuilder builder, PgnRecord record, string result)
    {
        var position = t_position ??= new Position(initializeStartingPosition: false);
        position.CopyFrom(record.InitialPosition);
        var moves = record.Mainline;
        var numberBlackMove = true;
        var lines = new MovetextLines(builder);
        Span<char> token = stackalloc char[MovetextToken.MaxLength];

        for (var ply = 0; ply < moves.Count; ply++)
        {
            var length = MovetextToken.Write(position, moves[ply], numberBlackMove, token);
            lines.AppendToken(token[..length]);

            var comment = record.GetComment(ply);
            numberBlackMove = comment is not null;
            if (comment is not null)
            {
                lines.AppendComment(comment);
            }
        }

        lines.AppendToken(result);
        lines.BreakLine();
    }

    private struct MovetextLines
    {
        private readonly StringBuilder _builder;
        private int _lineStart;

        internal MovetextLines(StringBuilder builder)
        {
            _builder = builder;
            _lineStart = builder.Length;
        }

        private readonly int Column => _builder.Length - _lineStart;

        internal void AppendToken(ReadOnlySpan<char> token)
        {
            if (Column > 0)
            {
                if (Column + 1 + token.Length <= MaxLineLength)
                {
                    _builder.Append(' ');
                }
                else
                {
                    BreakLine();
                }
            }

            _builder.Append(token);
        }

        internal void AppendComment(string comment)
        {
            var splitter = new PgnCommentSplitter(comment);
            while (splitter.HasNext)
            {
                switch (splitter.Next(Column, out var body))
                {
                    case PgnCommentStep.BreakLine:
                        BreakLine();
                        break;
                    case PgnCommentStep.LineComment:
                        AppendSeparator();
                        _builder.Append(';');
                        _builder.Append(body);
                        BreakLine();
                        break;
                    case PgnCommentStep.BraceComment:
                        AppendSeparator();
                        _builder.Append('{');
                        var bodyStart = _builder.Length;
                        _builder.Append(body);
                        _builder.Append('}');
                        var lastNewline = splitter.HasLineBreak ? body.LastIndexOf('\n') : -1;
                        if (lastNewline >= 0)
                        {
                            _lineStart = bodyStart + lastNewline + 1;
                        }

                        break;
                }
            }
        }

        internal void BreakLine()
        {
            _builder.Append('\n');
            _lineStart = _builder.Length;
        }

        private readonly void AppendSeparator()
        {
            if (Column > 0)
            {
                _builder.Append(' ');
            }
        }
    }
}
