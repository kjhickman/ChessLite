using ChessLite.Movement;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class SanWriter
{
    internal const int MaxLength = 7;

    internal static string Format(Position position, Move move)
    {
        Span<char> san = stackalloc char[MaxLength];
        var length = WriteMove(position, move, san);
        if (AttackGeneration.GivesCheck(position, move))
        {
            var afterMove = position.Clone();
            MoveExecutor.MakeMove(afterMove, move);
            san[length++] = GetCheckSuffix(afterMove);
        }

        return new string(san[..length]);
    }

    internal static int WriteMove(Position position, Move move, Span<char> destination)
    {
        switch (move.SpecialMoveType)
        {
            case SpecialMoveType.ShortCastle:
                "O-O".CopyTo(destination);
                return 3;
            case SpecialMoveType.LongCastle:
                "O-O-O".CopyTo(destination);
                return 5;
        }

        var length = 0;
        if (move.PieceType is not (PieceType.WhitePawn or PieceType.BlackPawn))
        {
            destination[length++] = Notation.GetSanPieceLetter(move.PieceType);
            length += WriteDisambiguation(position, move, destination[length..]);
        }
        else if (move.IsCapture)
        {
            destination[length++] = Notation.GetFileLetter(move.From.GetFile());
        }

        if (move.IsCapture)
        {
            destination[length++] = 'x';
        }

        length += Notation.WriteSquare(move.To, destination[length..]);
        if (move.PromotedPieceType != PromotedPieceType.None)
        {
            destination[length++] = '=';
            destination[length++] = Notation.GetPromotionLetter(move.PromotedPieceType, lowercase: false);
        }

        return length;
    }

    internal static char GetCheckSuffix(Position checkedPosition)
    {
        return MoveGeneration.HasLegalMove(checkedPosition) ? '+' : '#';
    }

    private static int WriteDisambiguation(Position position, Move move, Span<char> destination)
    {
        var others = OtherLegalOrigins(position, move);
        if (others.IsEmpty())
        {
            return 0;
        }

        var file = move.From.GetFile();
        var rank = move.From.GetRank();
        var sharesFile = others.Intersects(Constants.FileA << file);
        var sharesRank = others.Intersects(Bitboard.GetRankMask(rank));
        var length = 0;
        if (!sharesFile || sharesRank)
        {
            destination[length++] = Notation.GetFileLetter(file);
        }

        if (sharesFile)
        {
            destination[length++] = Notation.GetRankDigit(rank);
        }

        return length;
    }

    private static Bitboard OtherLegalOrigins(Position position, Move move)
    {
        var candidates = SanParser.CandidateOrigins(position, move.PieceType, move.To, move.IsCapture, ~Bitboard.Mask(move.From));
        Bitboard others = 0;
        while (candidates.IsNotEmpty())
        {
            var origin = candidates.GetFirstSquare();
            if (MoveGeneration.TryGetLegalMove(position, origin, move.To, PromotedPieceType.None, out _))
            {
                others |= Bitboard.Mask(origin);
            }

            candidates &= candidates - 1;
        }

        return others;
    }
}
