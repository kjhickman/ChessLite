using ChessLite.Primitives;

namespace ChessLite.Parsing;

internal static class UciParser
{
    internal static bool TryParse(ReadOnlySpan<char> uciMove, out Square from, out Square to, out PromotedPieceType promotion)
    {
        if (uciMove.Length is 4 or 5
            && Notation.TryParseSquare(uciMove[0], uciMove[1], out from)
            && Notation.TryParseSquare(uciMove[2], uciMove[3], out to)
            && TryParsePromotion(uciMove[4..], out promotion))
        {
            return true;
        }

        from = Square.None;
        to = Square.None;
        promotion = PromotedPieceType.None;
        return false;
    }

    private static bool TryParsePromotion(ReadOnlySpan<char> suffix, out PromotedPieceType promotion)
    {
        if (suffix.IsEmpty)
        {
            promotion = PromotedPieceType.None;
            return true;
        }

        return Notation.TryParsePromotion(suffix[0], lowercase: true, out promotion);
    }
}
