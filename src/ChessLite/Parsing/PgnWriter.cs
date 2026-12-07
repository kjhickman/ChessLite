using System.Text;
using ChessLite.Movement;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class PgnWriter
{
    private static readonly string[] SevenTagRoster =
    [
        "Event",
        "Site",
        "Date",
        "Round",
        "White",
        "Black",
    ];

    internal static string Format(PgnRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        var builder = new StringBuilder();
        AppendHeaders(builder, record);
        AppendMovetext(
            builder,
            record.InitialPosition.Clone(),
            record.Mainline,
            PgnResultCodec.Format(record.Result));
        return builder.ToString();
    }

    private static void AppendHeaders(StringBuilder builder, PgnRecord record)
    {
        foreach (var name in SevenTagRoster)
        {
            if (record.Headers.TryGetValue(name, out var value))
            {
                AppendHeader(builder, name, value);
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

    private static void AppendMovetext(
        StringBuilder builder,
        Position position,
        IReadOnlyList<Move> moves,
        string result)
    {
        var executor = new MoveExecutor();

        for (var moveIndex = 0; moveIndex < moves.Count; moveIndex++)
        {
            var move = moves[moveIndex];
            if (moveIndex > 0)
            {
                builder.Append(' ');
            }

            if (position.WhiteToMove)
            {
                builder.Append(position.FullmoveNumber);
                builder.Append(". ");
            }
            else if (moveIndex == 0)
            {
                builder.Append(position.FullmoveNumber);
                builder.Append("... ");
            }

            builder.Append(FormatSan(position, move, executor));
            executor.MakeMove(position, move);
        }

        if (moves.Count > 0)
        {
            builder.Append(' ');
        }

        builder.Append(result);
    }

    internal static string FormatSan(Position position, Move move)
    {
        return FormatSan(position, move, new MoveExecutor());
    }

    private static string FormatSan(Position position, Move move, MoveExecutor executor)
    {
        if (move.SpecialMoveType == SpecialMoveType.ShortCastle)
        {
            return AppendCheckSuffix(position, move, "O-O", executor);
        }

        if (move.SpecialMoveType == SpecialMoveType.LongCastle)
        {
            return AppendCheckSuffix(position, move, "O-O-O", executor);
        }

        Span<Move> moves = stackalloc Move[218];
        var moveCount = MoveGeneration.GenerateLegalMoves(position, moves);

        var pieceChar = GetPieceLetter(move.PieceType);
        var requiresFile = false;
        var requiresRank = false;

        if (pieceChar != '\0')
        {
            var ambiguousCount = 0;
            var fromFile = GetFile(move.From);
            var fromRank = GetRank(move.From);
            for (var i = 0; i < moveCount; i++)
            {
                var candidate = moves[i];
                if (candidate == move)
                {
                    continue;
                }

                if (candidate.PieceType != move.PieceType || candidate.To != move.To)
                {
                    continue;
                }

                if (candidate.PromotedPieceType != move.PromotedPieceType)
                {
                    continue;
                }

                if (candidate.IsCapture != move.IsCapture)
                {
                    continue;
                }

                ambiguousCount++;
                if (GetFile(candidate.From) != fromFile)
                {
                    requiresFile = true;
                }
                else
                {
                    requiresRank = true;
                }
            }

            if (ambiguousCount > 0 && !requiresFile && !requiresRank)
            {
                requiresFile = true;
            }
        }

        var builder = new StringBuilder();
        if (pieceChar != '\0')
        {
            builder.Append(pieceChar);
            if (requiresFile)
            {
                builder.Append((char)('a' + GetFile(move.From)));
            }
            if (requiresRank)
            {
                builder.Append((char)('1' + GetRank(move.From)));
            }
        }
        else if (move.IsCapture)
        {
            builder.Append((char)('a' + GetFile(move.From)));
        }

        if (move.IsCapture)
        {
            builder.Append('x');
        }

        AppendSquare(builder, move.To);

        if (move.PromotedPieceType != PromotedPieceType.None)
        {
            builder.Append('=');
            builder.Append(GetPromotionLetter(move.PromotedPieceType));
        }

        return AppendCheckSuffix(position, move, builder.ToString(), executor);
    }

    private static string AppendCheckSuffix(Position position, Move move, string san, MoveExecutor executor)
    {
        var next = position.Clone();
        executor.MakeMove(next, move);
        var isCheck = AttackGeneration.IsSquareAttacked(next,
            next.WhiteToMove ? next.WhiteKing.GetFirstSquare() : next.BlackKing.GetFirstSquare(),
            byWhite: !next.WhiteToMove);
        if (!isCheck)
        {
            return san;
        }

        Span<Move> moves = stackalloc Move[218];
        var replyCount = MoveGeneration.GenerateLegalMoves(next, moves);
        return replyCount == 0 ? san + '#' : san + '+';
    }

    private static void AppendSquare(StringBuilder builder, Square square)
    {
        builder.Append((char)('a' + GetFile(square)));
        builder.Append((char)('1' + GetRank(square)));
    }

    private static char GetPieceLetter(PieceType pieceType)
    {
        return pieceType switch
        {
            PieceType.WhiteKnight => 'N',
            PieceType.WhiteBishop => 'B',
            PieceType.WhiteRook => 'R',
            PieceType.WhiteQueen => 'Q',
            PieceType.WhiteKing => 'K',
            PieceType.BlackKnight => 'N',
            PieceType.BlackBishop => 'B',
            PieceType.BlackRook => 'R',
            PieceType.BlackQueen => 'Q',
            PieceType.BlackKing => 'K',
            _ => '\0'
        };
    }

    private static char GetPromotionLetter(PromotedPieceType promotedPieceType)
    {
        return promotedPieceType switch
        {
            PromotedPieceType.Queen => 'Q',
            PromotedPieceType.Rook => 'R',
            PromotedPieceType.Bishop => 'B',
            PromotedPieceType.Knight => 'N',
            _ => throw new ArgumentOutOfRangeException(nameof(promotedPieceType), promotedPieceType, "Invalid promotion type.")
        };
    }

    private static int GetFile(Square square)
    {
        return (int)square % 8;
    }

    private static int GetRank(Square square)
    {
        return (int)square / 8;
    }
}
