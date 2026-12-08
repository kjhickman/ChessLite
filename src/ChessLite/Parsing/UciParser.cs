using ChessLite.Movement;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class UciParser
{
    internal static bool TryParse(ReadOnlySpan<char> uciMove, out Square from, out Square to, out PromotedPieceType promotion)
    {
        if (uciMove.Length is 4 or 5
            && TryParseSquare(uciMove[0], uciMove[1], out from)
            && TryParseSquare(uciMove[2], uciMove[3], out to)
            && TryParsePromotion(uciMove[4..], out promotion))
        {
            return true;
        }

        from = Square.None;
        to = Square.None;
        promotion = PromotedPieceType.None;
        return false;
    }

    private static bool TryParseSquare(char file, char rank, out Square square)
    {
        var fileIndex = (uint)(file - 'a');
        var rankIndex = (uint)(rank - '1');
        if (fileIndex >= 8 || rankIndex >= 8)
        {
            square = Square.None;
            return false;
        }

        square = SquareExtensions.FromRankFile((int)rankIndex, (int)fileIndex);
        return true;
    }

    private static bool TryParsePromotion(ReadOnlySpan<char> suffix, out PromotedPieceType promotion)
    {
        promotion = suffix switch
        {
            ['n'] => PromotedPieceType.Knight,
            ['b'] => PromotedPieceType.Bishop,
            ['r'] => PromotedPieceType.Rook,
            ['q'] => PromotedPieceType.Queen,
            _ => PromotedPieceType.None,
        };

        return suffix.IsEmpty || promotion != PromotedPieceType.None;
    }

    internal static Move MoveFromUci(Position position, ReadOnlySpan<char> uciMove)
    {
        if (uciMove.Length is < 4 or > 5)
            throw new ArgumentException("Invalid UCI move format.", nameof(uciMove));

        var from = SquareFromUci(uciMove[..2]);
        var to = SquareFromUci(uciMove[2..4]);

        if (from == Square.None || to == Square.None)
        {
            throw new ArgumentOutOfRangeException(nameof(uciMove), "Square index out of range.");
        }

        var fromMask = Bitboard.Mask(from);
        var toMask = Bitboard.Mask(to);

        var specialMoveType = SpecialMoveType.None;

        var isPawnMove = (position.WhitePawns | position.BlackPawns).Intersects(fromMask);
        var isKingMove = (position.WhiteKing | position.BlackKing).Intersects(fromMask);
        var fromRank = (int)from / 8;
        var toRank = (int)to / 8;

        if (isKingMove && fromRank == toRank)
        {
            if (Math.Abs(from - to) == 2)
            {
                specialMoveType = from < to ? SpecialMoveType.ShortCastle : SpecialMoveType.LongCastle;
            }
        }
        else if (isPawnMove && position.EnPassantTarget == to)
        {
            specialMoveType = SpecialMoveType.EnPassant;
        }
        else if (isPawnMove && Math.Abs(from - to) == 16)
        {
            specialMoveType = SpecialMoveType.DoublePawnPush;
        }

        var isCapture = (toMask & position.AllPieces).IsNotEmpty() || specialMoveType == SpecialMoveType.EnPassant;
        var capturedPieceType = PieceType.None;
        if (specialMoveType == SpecialMoveType.EnPassant)
        {
            capturedPieceType = position.WhiteToMove ? PieceType.BlackPawn : PieceType.WhitePawn;
        }
        else if (isCapture)
        {
            capturedPieceType = GetPieceTypeAt(position, to, !position.WhiteToMove);
        }

        var promotedPieceType = PromotedPieceType.None;
        if (uciMove.Length == 5)
        {
            if (!isPawnMove)
            {
                throw new ArgumentException("Invalid UCI promotion.", nameof(uciMove));
            }

            promotedPieceType = uciMove[4] switch
            {
                'q' => PromotedPieceType.Queen,
                'r' => PromotedPieceType.Rook,
                'b' => PromotedPieceType.Bishop,
                'n' => PromotedPieceType.Knight,
                _ => throw new ArgumentException("Invalid UCI promotion.", nameof(uciMove))
            };
        }

        return new Move(from, to, promotedPieceType, GetPieceTypeAt(position, from, position.WhiteToMove), capturedPieceType, isCapture, specialMoveType);
    }

    private static Square SquareFromUci(ReadOnlySpan<char> square)
    {
        if (square.Length != 2)
            throw new ArgumentException("Invalid square length", nameof(square));

        var file = square[0];
        var rank = square[1];

        if (file < 'a' || file > 'h' || rank < '1' || rank > '8')
            throw new ArgumentException("Invalid UCI square.", nameof(file));

        return (Square)((rank - '1') * 8 + (file - 'a'));
    }

    private static PieceType GetPieceTypeAt(Position position, Square square, bool isWhite)
    {
        var mask = Bitboard.Mask(square);
        if (isWhite)
        {
            if ((position.WhitePawns & mask).IsNotEmpty()) return PieceType.WhitePawn;
            if ((position.WhiteKnights & mask).IsNotEmpty()) return PieceType.WhiteKnight;
            if ((position.WhiteBishops & mask).IsNotEmpty()) return PieceType.WhiteBishop;
            if ((position.WhiteRooks & mask).IsNotEmpty()) return PieceType.WhiteRook;
            if ((position.WhiteQueens & mask).IsNotEmpty()) return PieceType.WhiteQueen;
            if ((position.WhiteKing & mask).IsNotEmpty()) return PieceType.WhiteKing;
        }
        else
        {
            if ((position.BlackPawns & mask).IsNotEmpty()) return PieceType.BlackPawn;
            if ((position.BlackKnights & mask).IsNotEmpty()) return PieceType.BlackKnight;
            if ((position.BlackBishops & mask).IsNotEmpty()) return PieceType.BlackBishop;
            if ((position.BlackRooks & mask).IsNotEmpty()) return PieceType.BlackRook;
            if ((position.BlackQueens & mask).IsNotEmpty()) return PieceType.BlackQueen;
            if ((position.BlackKing & mask).IsNotEmpty()) return PieceType.BlackKing;
        }

        return PieceType.None;
    }
}
