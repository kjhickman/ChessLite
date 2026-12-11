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

        return HasLegalEnPassantAfterDoublePawnPush(position, candidatePawns);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool HasLegalEnPassantAfterDoublePawnPush(Position position, Bitboard candidatePawns)
    {
        var us = position.SideToMove;
        var king = position.Pieces(us, PieceKind.King);
        if (king.IsEmpty())
        {
            return false;
        }

        var kingSquare = king.GetFirstSquare();
        var epTarget = position.EnPassantTarget;
        while (candidatePawns.IsNotEmpty())
        {
            if (IsEnPassantLegal(position, us, kingSquare, candidatePawns.GetFirstSquare(), epTarget))
            {
                return true;
            }

            candidatePawns &= candidatePawns - 1;
        }

        return false;
    }

    /// <summary>
    /// Plays the en passant capture on the occupancy and tests whether the king is attacked afterwards.
    /// This covers pins along any line (including the rank both pawns leave) and whether the capture
    /// resolves a check. No other move may use the en passant square as a check evasion.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsEnPassantLegal(Position position, PlayerColor us, Square kingSquare, Square from, Square to)
    {
        var capturedSquare = us == PlayerColor.White ? to - 8 : to + 8;
        return !IsKingAttackedAfterMove(position, us, kingSquare, from, to, Bitboard.Mask(capturedSquare));
    }

    internal static bool IsKingAttackedAfterMove(Position position, PlayerColor us, Square kingSquare, Square from, Square to, Bitboard captured)
    {
        var occupied = (position.AllPieces & ~Bitboard.Mask(from) & ~captured) | Bitboard.Mask(to);
        return AttackGeneration.IsSquareAttacked(position, kingSquare, us.Opponent(), occupied, captured);
    }
}
