using ChessLite.Primitives;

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
}
