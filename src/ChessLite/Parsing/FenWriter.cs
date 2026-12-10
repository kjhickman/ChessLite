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

                builder.Append(Notation.GetPieceLetter(piece));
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

        if (CastlingLayout.FindOutermostRook(rooks, king, kingside: rook > king) == rook)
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

        builder.Append(Notation.GetFileLetter(enPassantTarget.GetFile()));
        builder.Append(Notation.GetRankDigit(enPassantTarget.GetRank()));
    }
}
