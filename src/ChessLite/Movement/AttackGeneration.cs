using System.Runtime.CompilerServices;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Movement;

internal static class AttackGeneration
{
    internal static Bitboard CalculateAttacks(Position position, PlayerColor color) =>
        CalculateAttacks(position, color, position.AllPieces);

    internal static Bitboard CalculateAttacksWithoutOpposingKing(Position position, PlayerColor color)
    {
        var kingMask = position.Pieces(color.Opponent(), PieceKind.King);
        return CalculateAttacks(position, color, position.AllPieces.ClearSquares(kingMask));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Bitboard CalculateAttacks(Position position, PlayerColor color, Bitboard occupancy)
    {
        Bitboard attacks = 0;
        attacks |= CalculatePawnAttacks(position.Pieces(color, PieceKind.Pawn), color);
        attacks |= CalculateKnightAttacks(position.Pieces(color, PieceKind.Knight));
        attacks |= CalculateBishopAttacks(position.Pieces(color, PieceKind.Bishop), occupancy);
        attacks |= CalculateRookAttacks(position.Pieces(color, PieceKind.Rook), occupancy);
        attacks |= CalculateQueenAttacks(position.Pieces(color, PieceKind.Queen), occupancy);
        attacks |= CalculateKingAttacks(position.Pieces(color, PieceKind.King));
        return attacks;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsSquareAttacked(Position position, Square square, PlayerColor attacker) =>
        IsSquareAttacked(position, square, attacker, position.AllPieces, excluded: 0);

    /// <summary>
    /// Determines whether <paramref name="attacker"/> attacks <paramref name="square"/> when sliders are blocked
    /// by <paramref name="occupancy"/> and the pieces on <paramref name="excluded"/> are off the board.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsSquareAttacked(Position position, Square square, PlayerColor attacker, Bitboard occupancy, Bitboard excluded)
    {
        var remaining = ~excluded;
        return (GetNonSliderAttackers(position, square, attacker) & remaining).IsNotEmpty()
            || (MagicBitboards.GetBishopAttacks(square, occupancy) & position.DiagonalSliders(attacker) & remaining).IsNotEmpty()
            || (MagicBitboards.GetRookAttacks(square, occupancy) & position.OrthogonalSliders(attacker) & remaining).IsNotEmpty();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Bitboard GetNonSliderAttackers(Position position, Square square, PlayerColor attacker)
    {
        var pawns = position.Pieces(attacker, PieceKind.Pawn);
        var knights = position.Pieces(attacker, PieceKind.Knight);
        var king = position.Pieces(attacker, PieceKind.King);
        return (AttackTables.GetPawnAttacks(square, attacker.Opponent()) & pawns)
            | (AttackTables.KnightAttacks[(int)square] & knights)
            | (AttackTables.KingAttacks[(int)square] & king);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Bitboard GetAttackersTo(Position position, Square square, Bitboard occupancy)
    {
        var queens = position.WhiteQueens | position.BlackQueens;
        var attackers = (AttackTables.GetPawnAttacks(square, PlayerColor.Black) & position.WhitePawns)
            | (AttackTables.GetPawnAttacks(square, PlayerColor.White) & position.BlackPawns)
            | (AttackTables.KnightAttacks[(int)square] & (position.WhiteKnights | position.BlackKnights))
            | (AttackTables.KingAttacks[(int)square] & (position.WhiteKing | position.BlackKing))
            | (MagicBitboards.GetBishopAttacks(square, occupancy) & (position.WhiteBishops | position.BlackBishops | queens))
            | (MagicBitboards.GetRookAttacks(square, occupancy) & (position.WhiteRooks | position.BlackRooks | queens));
        return attackers & occupancy;
    }

    internal static bool GivesCheck(Position position, Move move)
    {
        var mover = position.SideToMove;
        var enemyKingSquare = position.KingSquare(mover.Opponent());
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
        var pawns = position.Pieces(mover, PieceKind.Pawn) & surviving;
        var knights = position.Pieces(mover, PieceKind.Knight) & surviving;
        var queens = position.Pieces(mover, PieceKind.Queen) & surviving;
        var bishopsQueens = (position.Pieces(mover, PieceKind.Bishop) & surviving) | queens;
        var rooksQueens = (position.Pieces(mover, PieceKind.Rook) & surviving) | queens | rookArrival;
        var king = position.Pieces(mover, PieceKind.King) & surviving;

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

        return (AttackTables.GetPawnAttacks(enemyKingSquare, mover.Opponent()) & pawns).IsNotEmpty()
            || (AttackTables.KnightAttacks[(int)enemyKingSquare] & knights).IsNotEmpty()
            || (AttackTables.KingAttacks[(int)enemyKingSquare] & king).IsNotEmpty()
            || (bishopsQueens.IsNotEmpty() && (MagicBitboards.GetBishopAttacks(enemyKingSquare, occupied) & bishopsQueens).IsNotEmpty())
            || (rooksQueens.IsNotEmpty() && (MagicBitboards.GetRookAttacks(enemyKingSquare, occupied) & rooksQueens).IsNotEmpty());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Bitboard CalculatePawnAttacks(Bitboard pawns, PlayerColor color)
    {
        return color == PlayerColor.White
            ? ((pawns & ~Constants.FileA) << 7) | ((pawns & ~Constants.FileH) << 9)
            : ((pawns & ~Constants.FileA) >> 9) | ((pawns & ~Constants.FileH) >> 7);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Bitboard CalculateKingAttacks(Bitboard king)
    {
        if (king.IsEmpty()) return 0;
        var square = king.GetFirstSquare();
        return AttackTables.KingAttacks[(int)square];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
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
