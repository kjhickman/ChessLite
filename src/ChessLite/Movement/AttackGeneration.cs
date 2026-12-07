using System.Runtime.CompilerServices;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Movement;

internal static class AttackGeneration
{
    internal static Bitboard CalculateAttacks(Position position, bool forWhite) =>
        CalculateAttacks(position, forWhite, position.AllPieces);

    internal static Bitboard CalculateAttacksWithoutOpposingKing(Position position, bool forWhite)
    {
        var kingMask = forWhite ? position.BlackKing : position.WhiteKing;
        return CalculateAttacks(position, forWhite, position.AllPieces.ClearSquares(kingMask));
    }

    private static Bitboard CalculateAttacks(Position position, bool forWhite, Bitboard occupancy)
    {
        Bitboard attacks = 0;

        var pawns = forWhite ? position.WhitePawns : position.BlackPawns;
        attacks |= CalculatePawnAttacks(pawns, forWhite);

        var knights = forWhite ? position.WhiteKnights : position.BlackKnights;
        attacks |= CalculateKnightAttacks(knights);

        var bishops = forWhite ? position.WhiteBishops : position.BlackBishops;
        attacks |= CalculateBishopAttacks(bishops, occupancy);

        var rooks = forWhite ? position.WhiteRooks : position.BlackRooks;
        attacks |= CalculateRookAttacks(rooks, occupancy);

        var queens = forWhite ? position.WhiteQueens : position.BlackQueens;
        attacks |= CalculateQueenAttacks(queens, occupancy);

        var king = forWhite ? position.WhiteKing : position.BlackKing;
        attacks |= CalculateKingAttacks(king);

        return attacks;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsSquareAttacked(Position position, Square square, bool byWhite)
    {
        var occupied = position.AllPieces;
        return (AttackTables.GetPawnAttacks(square, !byWhite) & (byWhite ? position.WhitePawns : position.BlackPawns)).IsNotEmpty()
            || (AttackTables.KnightAttacks[(int)square] & (byWhite ? position.WhiteKnights : position.BlackKnights)).IsNotEmpty()
            || (AttackTables.KingAttacks[(int)square] & (byWhite ? position.WhiteKing : position.BlackKing)).IsNotEmpty()
            || (MagicBitboards.GetBishopAttacks(square, occupied)
                & (byWhite ? position.WhiteBishops | position.WhiteQueens : position.BlackBishops | position.BlackQueens)).IsNotEmpty()
            || (MagicBitboards.GetRookAttacks(square, occupied)
                & (byWhite ? position.WhiteRooks | position.WhiteQueens : position.BlackRooks | position.BlackQueens)).IsNotEmpty();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Bitboard GetAttackersTo(Position position, Square square, Bitboard occupancy)
    {
        var queens = position.WhiteQueens | position.BlackQueens;
        var attackers = (AttackTables.GetPawnAttacks(square, isWhite: false) & position.WhitePawns)
            | (AttackTables.GetPawnAttacks(square, isWhite: true) & position.BlackPawns)
            | (AttackTables.KnightAttacks[(int)square] & (position.WhiteKnights | position.BlackKnights))
            | (AttackTables.KingAttacks[(int)square] & (position.WhiteKing | position.BlackKing))
            | (MagicBitboards.GetBishopAttacks(square, occupancy) & (position.WhiteBishops | position.BlackBishops | queens))
            | (MagicBitboards.GetRookAttacks(square, occupancy) & (position.WhiteRooks | position.BlackRooks | queens));
        return attackers & occupancy;
    }

    internal static bool GivesCheck(Position position, Move move)
    {
        var movedByWhite = position.WhiteToMove;
        var enemyKingSquare = (movedByWhite ? position.BlackKing : position.WhiteKing).GetFirstSquare();
        var fromMask = Bitboard.Mask(move.From);
        var toMask = Bitboard.Mask(move.To);
        var cleared = fromMask;
        var arrivals = toMask;
        Bitboard rookArrival = 0;

        var special = move.SpecialMoveType;
        if (special == SpecialMoveType.EnPassant)
        {
            cleared |= Bitboard.Mask(move.CaptureSquare);
        }
        else if (special is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle)
        {
            var (rookFrom, rookTo) = move.GetCastlingRookSquares();
            cleared |= Bitboard.Mask(rookFrom);
            rookArrival = Bitboard.Mask(rookTo);
            arrivals |= rookArrival;
        }

        var occupied = position.AllPieces.ClearSquares(cleared).SetSquares(arrivals);
        var surviving = ~cleared;
        var pawns = (movedByWhite ? position.WhitePawns : position.BlackPawns) & surviving;
        var knights = (movedByWhite ? position.WhiteKnights : position.BlackKnights) & surviving;
        var queens = (movedByWhite ? position.WhiteQueens : position.BlackQueens) & surviving;
        var bishopsQueens = ((movedByWhite ? position.WhiteBishops : position.BlackBishops) & surviving) | queens;
        var rooksQueens = ((movedByWhite ? position.WhiteRooks : position.BlackRooks) & surviving) | queens | rookArrival;
        var king = (movedByWhite ? position.WhiteKing : position.BlackKing) & surviving;

        switch (move.PlacedPieceType)
        {
            case PieceType.WhitePawn:
            case PieceType.BlackPawn:
                pawns |= toMask;
                break;
            case PieceType.WhiteKnight:
            case PieceType.BlackKnight:
                knights |= toMask;
                break;
            case PieceType.WhiteBishop:
            case PieceType.BlackBishop:
                bishopsQueens |= toMask;
                break;
            case PieceType.WhiteRook:
            case PieceType.BlackRook:
                rooksQueens |= toMask;
                break;
            case PieceType.WhiteQueen:
            case PieceType.BlackQueen:
                bishopsQueens |= toMask;
                rooksQueens |= toMask;
                break;
            case PieceType.WhiteKing:
            case PieceType.BlackKing:
                king |= toMask;
                break;
        }

        return (AttackTables.GetPawnAttacks(enemyKingSquare, !movedByWhite) & pawns).IsNotEmpty()
            || (AttackTables.KnightAttacks[(int)enemyKingSquare] & knights).IsNotEmpty()
            || (AttackTables.KingAttacks[(int)enemyKingSquare] & king).IsNotEmpty()
            || (bishopsQueens.IsNotEmpty() && (MagicBitboards.GetBishopAttacks(enemyKingSquare, occupied) & bishopsQueens).IsNotEmpty())
            || (rooksQueens.IsNotEmpty() && (MagicBitboards.GetRookAttacks(enemyKingSquare, occupied) & rooksQueens).IsNotEmpty());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Bitboard CalculatePawnAttacks(Bitboard pawns, bool forWhite)
    {
        return forWhite
            ? ((pawns & ~Constants.FileA) << 7) | ((pawns & ~Constants.FileH) << 9)
            : ((pawns & ~Constants.FileA) >> 9) | ((pawns & ~Constants.FileH) >> 7);
    }

    internal static Bitboard CalculateKnightAttacks(Bitboard knights)
    {
        Bitboard attacks = 0;
        var currentKnights = knights;

        while (currentKnights.IsNotEmpty())
        {
            var square = currentKnights.GetFirstSquare();
            attacks |= AttackTables.KnightAttacks[(int)square];
            currentKnights &= currentKnights - 1;
        }

        return attacks;
    }

    internal static Bitboard CalculateKingAttacks(Bitboard king)
    {
        if (king.IsEmpty()) return 0;
        var square = king.GetFirstSquare();
        return AttackTables.KingAttacks[(int)square];
    }

    internal static Bitboard CalculateBishopAttacks(Bitboard bishops, Bitboard allPieces)
    {
        Bitboard attacks = 0;
        var currentBishops = bishops;

        while (currentBishops.IsNotEmpty())
        {
            var square = currentBishops.GetFirstSquare();
            attacks |= MagicBitboards.GetBishopAttacks(square, allPieces);
            currentBishops &= currentBishops - 1;
        }

        return attacks;
    }

    internal static Bitboard CalculateRookAttacks(Bitboard rooks, Bitboard allPieces)
    {
        Bitboard attacks = 0;
        var currentRooks = rooks;

        while (currentRooks.IsNotEmpty())
        {
            var square = currentRooks.GetFirstSquare();
            attacks |= MagicBitboards.GetRookAttacks(square, allPieces);
            currentRooks &= currentRooks - 1;
        }

        return attacks;
    }

    internal static Bitboard CalculateQueenAttacks(Bitboard queens, Bitboard allPieces)
    {
        Bitboard attacks = 0;
        var currentQueens = queens;

        while (currentQueens.IsNotEmpty())
        {
            var square = currentQueens.GetFirstSquare();
            attacks |= MagicBitboards.GetQueenAttacks(square, allPieces);
            currentQueens &= currentQueens - 1;
        }

        return attacks;
    }
}
