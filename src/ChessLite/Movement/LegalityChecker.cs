using System.Runtime.CompilerServices;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Movement;

internal static class LegalityChecker
{
    internal static bool IsEnPassantPinned(Position position, Move move, Square kingSquare)
    {
        // If king is not on the same rank, no horizontal pin possible
        if (kingSquare.GetRank() != move.From.GetRank()) return false;

        var capturedPawnSquare = position.WhiteToMove
            ? move.To - 8
            : move.To + 8;

        // Create bitboard with both pawns removed
        var allPiecesWithoutPawns = position.AllPieces
            .ClearSquare(move.From)
            .ClearSquare(capturedPawnSquare);

        // Get enemy rooks/queens
        var enemyRooksQueens = position.WhiteToMove
            ? position.BlackRooks | position.BlackQueens
            : position.WhiteRooks | position.WhiteQueens;

        if (enemyRooksQueens == 0) return false;

        // Check for horizontal pin in ONE pass using magic bitboards
        var horizontalAttacks = MagicBitboards.GetRookAttacks(kingSquare, allPiecesWithoutPawns);
        return horizontalAttacks.Intersects(enemyRooksQueens);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool HasLegalEnPassant(Position position)
    {
        var epTarget = position.EnPassantTarget;
        if (epTarget == Square.None)
        {
            return false;
        }

        var isWhite = position.WhiteToMove;
        if (epTarget.GetRank() != (isWhite ? 5 : 2))
        {
            return false;
        }

        var friendlyPawns = isWhite ? position.WhitePawns : position.BlackPawns;

        var candidatePawns = isWhite
            ? AttackTables.BlackPawnAttacks[(int)epTarget] & friendlyPawns
            : AttackTables.WhitePawnAttacks[(int)epTarget] & friendlyPawns;

        if (candidatePawns.IsEmpty())
        {
            return false;
        }

        var capturedPawnSquare = isWhite ? epTarget - 8 : epTarget + 8;
        var enemyPawns = isWhite ? position.BlackPawns : position.WhitePawns;

        if ((enemyPawns & Bitboard.Mask(capturedPawnSquare)).IsEmpty()
            || (position.AllPieces & Bitboard.Mask(epTarget)).IsNotEmpty())
        {
            return false;
        }

        var king = isWhite ? position.WhiteKing : position.BlackKing;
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
        var king = position.WhiteToMove ? position.WhiteKing : position.BlackKing;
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
        var isWhite = position.WhiteToMove;
        var capturedPawnSquare = isWhite ? position.EnPassantTarget - 8 : position.EnPassantTarget + 8;
        var enemyPawns = isWhite ? position.BlackPawns : position.WhitePawns;
        var enemyPawnsRemaining = enemyPawns.ClearSquare(capturedPawnSquare);
        var enemyKnights = isWhite ? position.BlackKnights : position.WhiteKnights;
        var enemyKing = isWhite ? position.BlackKing : position.WhiteKing;
        var pawnAttacksToKing = isWhite
            ? AttackTables.WhitePawnAttacks[(int)kingSquare]
            : AttackTables.BlackPawnAttacks[(int)kingSquare];

        return (pawnAttacksToKing & enemyPawnsRemaining).IsNotEmpty()
            || (AttackTables.KnightAttacks[(int)kingSquare] & enemyKnights).IsNotEmpty()
            || (AttackTables.KingAttacks[(int)kingSquare] & enemyKing).IsNotEmpty();
    }

    private static bool HasEnPassantAvoidingSliderCheck(
        Position position,
        Bitboard candidatePawns,
        Square kingSquare)
    {
        var isWhite = position.WhiteToMove;
        var enemyBishopsQueens = isWhite
            ? position.BlackBishops | position.BlackQueens
            : position.WhiteBishops | position.WhiteQueens;
        var enemyRooksQueens = isWhite
            ? position.BlackRooks | position.BlackQueens
            : position.WhiteRooks | position.WhiteQueens;

        if (enemyBishopsQueens.IsEmpty() && enemyRooksQueens.IsEmpty())
        {
            return true;
        }

        var epTarget = position.EnPassantTarget;
        var capturedPawnSquare = isWhite ? epTarget - 8 : epTarget + 8;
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsSlidingPiece(PieceType pieceType)
    {
        return pieceType
            is PieceType.WhiteBishop
            or PieceType.BlackBishop
            or PieceType.WhiteRook
            or PieceType.BlackRook
            or PieceType.WhiteQueen
            or PieceType.BlackQueen;
    }

}
