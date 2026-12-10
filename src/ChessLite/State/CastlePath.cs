using ChessLite.Movement;
using ChessLite.Primitives;

namespace ChessLite.State;

internal readonly struct CastlePath
{
    private const int FileB = 1;

    internal readonly Move Castle;

    internal readonly Bitboard MustBeEmpty;

    internal readonly Bitboard MustBeSafe;

    internal readonly Bitboard ShieldedFrom;

    internal CastlePath(Square kingFrom, Square rookFrom)
    {
        Castle = Move.CreateCastle(kingFrom, rookFrom);
        var rookTo = Castle.GetCastlingRookSquares().To;
        var kingSquares = SquaresFromTo(kingFrom, Castle.To);
        MustBeSafe = kingSquares;
        MustBeEmpty = (kingSquares | SquaresFromTo(rookFrom, rookTo)) & ~(Bitboard.Mask(kingFrom) | Bitboard.Mask(rookFrom));
        ShieldedFrom = Castle.SpecialMoveType == SpecialMoveType.LongCastle && rookFrom.GetFile() == FileB
            ? Bitboard.Mask(rookFrom - 1)
            : 0;
    }

    internal Square RookFrom => Castle.GetCastlingRookSquares().From;

    private static Bitboard SquaresFromTo(Square first, Square second)
    {
        var low = Math.Min((int)first, (int)second);
        var high = Math.Max((int)first, (int)second);
        return ((2UL << high) - 1) & ~((1UL << low) - 1);
    }
}
