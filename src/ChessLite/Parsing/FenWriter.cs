using System.Text;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class FenWriter
{
    internal static string Format(Position position)
    {
        var builder = new StringBuilder();
        AppendPiecePlacement(builder, position);
        builder.Append(position.WhiteToMove ? " w " : " b ");
        AppendCastlingRights(builder, position);
        builder.Append(' ');
        AppendEnPassant(builder, position.EnPassantTarget);
        builder.Append(' ');
        builder.Append(position.HalfmoveClock);
        builder.Append(' ');
        builder.Append(position.FullmoveNumber);
        return builder.ToString();
    }

    internal static string Format(Game game)
    {
        return Format(game.Position);
    }

    private static void AppendPiecePlacement(StringBuilder builder, Position position)
    {
        for (var rank = 7; rank >= 0; rank--)
        {
            var emptyCount = 0;
            for (var file = 0; file < 8; file++)
            {
                var square = SquareExtensions.FromRankFile(rank, file);
                var piece = position.PieceAt(square);
                if (piece == PieceType.None)
                {
                    emptyCount++;
                    continue;
                }

                if (emptyCount > 0)
                {
                    builder.Append(emptyCount);
                    emptyCount = 0;
                }

                builder.Append(PieceToChar(piece));
            }

            if (emptyCount > 0)
            {
                builder.Append(emptyCount);
            }

            if (rank > 0)
            {
                builder.Append('/');
            }
        }
    }

    private static void AppendCastlingRights(StringBuilder builder, Position position)
    {
        if (position.CastlingRights == CastlingRights.None)
        {
            builder.Append('-');
            return;
        }

        var whiteKing = position.WhiteKing.GetFirstSquare();
        var blackKing = position.BlackKing.GetFirstSquare();
        AppendCastlingRight(builder, position.WhiteKingsideRook, position.WhiteRooks, whiteKing, 'K');
        AppendCastlingRight(builder, position.WhiteQueensideRook, position.WhiteRooks, whiteKing, 'Q');
        AppendCastlingRight(builder, position.BlackKingsideRook, position.BlackRooks, blackKing, 'k');
        AppendCastlingRight(builder, position.BlackQueensideRook, position.BlackRooks, blackKing, 'q');
    }

    private static void AppendCastlingRight(StringBuilder builder, Square rook, Bitboard rooks, Square king, char outermostLetter)
    {
        if (rook == Square.None)
        {
            return;
        }

        if (FenParser.FindOutermostRook(rooks, king, kingside: rook > king) == rook)
        {
            builder.Append(outermostLetter);
            return;
        }

        var fileA = char.IsAsciiLetterUpper(outermostLetter) ? 'A' : 'a';
        builder.Append((char)(fileA + rook.GetFile()));
    }

    private static void AppendEnPassant(StringBuilder builder, Square enPassantTarget)
    {
        if (enPassantTarget == Square.None)
        {
            builder.Append('-');
            return;
        }

        var file = (int)enPassantTarget % 8;
        var rank = (int)enPassantTarget / 8;
        builder.Append((char)('a' + file));
        builder.Append((char)('1' + rank));
    }

    private static char PieceToChar(PieceType pieceType)
    {
        return pieceType switch
        {
            PieceType.WhitePawn => 'P',
            PieceType.WhiteKnight => 'N',
            PieceType.WhiteBishop => 'B',
            PieceType.WhiteRook => 'R',
            PieceType.WhiteQueen => 'Q',
            PieceType.WhiteKing => 'K',
            PieceType.BlackPawn => 'p',
            PieceType.BlackKnight => 'n',
            PieceType.BlackBishop => 'b',
            PieceType.BlackRook => 'r',
            PieceType.BlackQueen => 'q',
            PieceType.BlackKing => 'k',
            _ => throw new ArgumentOutOfRangeException(nameof(pieceType), pieceType, "Invalid piece type."),
        };
    }
}
