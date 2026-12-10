using System.Runtime.CompilerServices;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Movement;

internal static class LegalityChecker
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool HasLegalEnPassant(Position position)
    {
        var epTarget = position.EnPassantTarget;
        if (epTarget == Square.None)
        {
            return false;
        }

        var us = position.SideToMove;
        var opponent = us.Opponent();
        if (epTarget.GetRank() != (us == PlayerColor.White ? 5 : 2))
        {
            return false;
        }

        var candidatePawns = AttackTables.GetPawnAttacks(epTarget, opponent) & position.Pieces(us, PieceKind.Pawn);
        if (candidatePawns.IsEmpty())
        {
            return false;
        }

        var capturedPawnSquare = us == PlayerColor.White ? epTarget - 8 : epTarget + 8;
        if ((position.Pieces(opponent, PieceKind.Pawn) & Bitboard.Mask(capturedPawnSquare)).IsEmpty()
            || (position.AllPieces & Bitboard.Mask(epTarget)).IsNotEmpty())
        {
            return false;
        }

        var king = position.Pieces(us, PieceKind.King);
        if (king.IsEmpty())
        {
            return false;
        }

        var kingSquare = king.GetFirstSquare();

        if (IsKingAttackedByNonSliderAfterEnPassant(position, kingSquare))
        {
            return false;
        }

        return HasEnPassantAvoidingSliderCheck(position, candidatePawns, kingSquare);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool HasLegalEnPassantAfterDoublePawnPush(Position position, Bitboard candidatePawns)
    {
        var king = position.Pieces(position.SideToMove, PieceKind.King);
        if (king.IsEmpty())
        {
            return false;
        }

        var kingSquare = king.GetFirstSquare();
        return !IsKingAttackedByNonSliderAfterEnPassant(position, kingSquare)
            && HasEnPassantAvoidingSliderCheck(position, candidatePawns, kingSquare);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsKingAttackedByNonSliderAfterEnPassant(Position position, Square kingSquare)
    {
        var us = position.SideToMove;
        var opponent = us.Opponent();
        var capturedPawnSquare = us == PlayerColor.White ? position.EnPassantTarget - 8 : position.EnPassantTarget + 8;
        var enemyPawnsRemaining = position.Pieces(opponent, PieceKind.Pawn).ClearSquare(capturedPawnSquare);

        return (AttackTables.GetPawnAttacks(kingSquare, us) & enemyPawnsRemaining).IsNotEmpty()
            || (AttackTables.KnightAttacks[(int)kingSquare] & position.Pieces(opponent, PieceKind.Knight)).IsNotEmpty()
            || (AttackTables.KingAttacks[(int)kingSquare] & position.Pieces(opponent, PieceKind.King)).IsNotEmpty();
    }

    private static bool HasEnPassantAvoidingSliderCheck(
        Position position,
        Bitboard candidatePawns,
        Square kingSquare)
    {
        var us = position.SideToMove;
        var opponent = us.Opponent();
        var enemyBishopsQueens = position.DiagonalSliders(opponent);
        var enemyRooksQueens = position.OrthogonalSliders(opponent);

        if (enemyBishopsQueens.IsEmpty() && enemyRooksQueens.IsEmpty())
        {
            return true;
        }

        var epTarget = position.EnPassantTarget;
        var capturedPawnSquare = us == PlayerColor.White ? epTarget - 8 : epTarget + 8;
        var baseOcc = (position.AllPieces ^ Bitboard.Mask(capturedPawnSquare)) | Bitboard.Mask(epTarget);

        while (candidatePawns.IsNotEmpty())
        {
            var from = candidatePawns.GetFirstSquare();
            var occ = baseOcc ^ Bitboard.Mask(from);

            var exposesCheck = (enemyBishopsQueens.IsNotEmpty()
                    && (MagicBitboards.GetBishopAttacks(kingSquare, occ) & enemyBishopsQueens).IsNotEmpty())
                || (enemyRooksQueens.IsNotEmpty()
                    && (MagicBitboards.GetRookAttacks(kingSquare, occ) & enemyRooksQueens).IsNotEmpty());

            if (!exposesCheck)
            {
                return true;
            }

            candidatePawns &= candidatePawns - 1;
        }

        return false;
    }
}
