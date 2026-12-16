using System.Globalization;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class FenWriter
{
    private const int MaxLength = 128;

    internal static string Format(Position position)
    {
        Span<char> fen = stackalloc char[MaxLength];
        return new string(fen[..Write(position, fen)]);
    }

    internal static bool Matches(Position position, ReadOnlySpan<char> text)
    {
        Span<char> fen = stackalloc char[MaxLength];
        return fen[..Write(position, fen)].SequenceEqual(text);
    }

    private static int Write(Position position, Span<char> fen)
    {
        var length = 0;
        AppendPiecePlacement(fen, ref length, position);
        fen[length++] = ' ';
        fen[length++] = position.SideToMove == PlayerColor.White ? 'w' : 'b';
        fen[length++] = ' ';
        AppendCastlingRights(fen, ref length, position);
        fen[length++] = ' ';
        AppendEnPassant(fen, ref length, position.EnPassantTarget);
        fen[length++] = ' ';
        AppendNumber(fen, ref length, position.HalfmoveClock);
        fen[length++] = ' ';
        AppendNumber(fen, ref length, position.FullmoveNumber);
        return length;
    }

    internal static string Format(Game game)
    {
        return Format(game.Position);
    }

    private static void AppendPiecePlacement(Span<char> fen, ref int length, Position position)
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
                    fen[length++] = (char)('0' + emptyCount);
                    emptyCount = 0;
                }

                fen[length++] = Notation.GetPieceLetter(piece);
            }

            if (emptyCount > 0)
            {
                fen[length++] = (char)('0' + emptyCount);
            }

            if (rank > 0)
            {
                fen[length++] = '/';
            }
        }
    }

    private static void AppendCastlingRights(Span<char> fen, ref int length, Position position)
    {
        if (position.CastlingRights == CastlingRights.None)
        {
            fen[length++] = '-';
            return;
        }

        var whiteKing = position.WhiteKing.GetFirstSquare();
        var blackKing = position.BlackKing.GetFirstSquare();
        AppendCastlingRight(fen, ref length, position.WhiteKingsideRook, position.WhiteRooks, whiteKing, 'K');
        AppendCastlingRight(fen, ref length, position.WhiteQueensideRook, position.WhiteRooks, whiteKing, 'Q');
        AppendCastlingRight(fen, ref length, position.BlackKingsideRook, position.BlackRooks, blackKing, 'k');
        AppendCastlingRight(fen, ref length, position.BlackQueensideRook, position.BlackRooks, blackKing, 'q');
    }

    private static void AppendCastlingRight(Span<char> fen, ref int length, Square rook, Bitboard rooks, Square king, char outermostLetter)
    {
        if (rook == Square.None)
        {
            return;
        }

        if (CastlingLayout.FindOutermostRook(rooks, king, kingside: rook > king) == rook)
        {
            fen[length++] = outermostLetter;
            return;
        }

        var file = Notation.GetFileLetter(rook.GetFile());
        fen[length++] = char.IsAsciiLetterUpper(outermostLetter) ? char.ToUpperInvariant(file) : file;
    }

    private static void AppendEnPassant(Span<char> fen, ref int length, Square enPassantTarget)
    {
        if (enPassantTarget == Square.None)
        {
            fen[length++] = '-';
            return;
        }

        length += Notation.WriteSquare(enPassantTarget, fen[length..]);
    }

    private static void AppendNumber(Span<char> fen, ref int length, int value)
    {
        value.TryFormat(fen[length..], out var written, provider: CultureInfo.InvariantCulture);
        length += written;
    }
}
