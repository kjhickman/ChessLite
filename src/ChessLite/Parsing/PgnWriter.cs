using System.Text;
using ChessLite.Movement;

namespace ChessLite.Parsing;

internal static class PgnWriter
{
    private static readonly (string Name, string UnknownTag)[] SevenTagRoster =
    [
        ("Event", "[Event \"?\"]\n"),
        ("Site", "[Site \"?\"]\n"),
        ("Date", "[Date \"????.??.??\"]\n"),
        ("Round", "[Round \"?\"]\n"),
        ("White", "[White \"?\"]\n"),
        ("Black", "[Black \"?\"]\n"),
    ];

    internal static string Format(PgnRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        var builder = new StringBuilder(256);
        AppendHeaders(builder, record);
        AppendMovetext(builder, record, PgnResultCodec.Format(record.Result));
        return builder.ToString();
    }

    private static void AppendHeaders(StringBuilder builder, PgnRecord record)
    {
        foreach (var (name, unknownTag) in SevenTagRoster)
        {
            if (record.Headers.TryGetValue(name, out var value))
            {
                AppendHeader(builder, name, value);
            }
            else
            {
                builder.Append(unknownTag);
            }
        }

        AppendHeader(builder, "Result", record.Headers["Result"]);

        foreach (var header in record.Headers)
        {
            if (IsCanonicalHeader(header.Key))
            {
                continue;
            }

            AppendHeader(builder, header.Key, header.Value);
        }

        if (record.Headers.TryGetValue("SetUp", out var setUp))
        {
            AppendHeader(builder, "SetUp", setUp);
        }
        if (record.Headers.TryGetValue("FEN", out var fen))
        {
            AppendHeader(builder, "FEN", fen);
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

    private static bool IsCanonicalHeader(string name)
    {
        return name is "Event" or "Site" or "Date" or "Round" or "White" or "Black"
            or "Result" or "SetUp" or "FEN";
    }

    private static void AppendMovetext(StringBuilder builder, PgnRecord record, string result)
    {
        var position = record.InitialPosition.Clone();
        var moves = record.Mainline;
        var numberBlackMove = true;
        Span<char> san = stackalloc char[SanWriter.MaxLength];

        for (var ply = 0; ply < moves.Count; ply++)
        {
            var move = moves[ply];
            AppendSeparator(builder);
            if (position.SideToMove == PlayerColor.White)
            {
                builder.Append(position.FullmoveNumber);
                builder.Append(". ");
            }
            else if (numberBlackMove)
            {
                builder.Append(position.FullmoveNumber);
                builder.Append("... ");
            }

            var sanLength = SanWriter.WriteMove(position, move, san);
            var givesCheck = AttackGeneration.GivesCheck(position, move);
            MoveExecutor.MakeMove(position, move);
            if (givesCheck)
            {
                san[sanLength++] = SanWriter.GetCheckSuffix(position);
            }

            builder.Append(san[..sanLength]);

            var comment = record.GetComment(ply);
            numberBlackMove = comment is not null;
            if (comment is not null)
            {
                AppendComment(builder, comment);
            }
        }

        AppendSeparator(builder);
        builder.Append(result);
    }

    private static void AppendSeparator(StringBuilder builder)
    {
        if (builder[^1] != '\n')
        {
            builder.Append(' ');
        }
    }

    private static void AppendComment(StringBuilder builder, string comment)
    {
        if (!comment.Contains('}'))
        {
            builder.Append(" {");
            builder.Append(comment);
            builder.Append('}');
            return;
        }

        builder.Append(" ;");
        for (var index = 0; index < comment.Length; index++)
        {
            var character = comment[index];
            if (!PgnLexer.IsLineBreak(character))
            {
                builder.Append(character);
                continue;
            }

            builder.Append(' ');
            if (character == '\r' && index + 1 < comment.Length && comment[index + 1] == '\n')
            {
                index++;
            }
        }

        builder.Append('\n');
    }
}
