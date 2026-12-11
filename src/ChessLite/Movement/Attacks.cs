using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using ChessLite.Primitives;

namespace ChessLite.Movement;

/// <summary>Gets attacked squares for pieces without checking move legality.</summary>
public static class Attacks
{
    /// <summary>Gets the diagonal attack squares of a pawn.</summary>
    /// <param name="square">The pawn's square.</param>
    /// <param name="isWhite"><see langword="true"/> for a white pawn. Otherwise, the pawn is black.</param>
    /// <returns>The attacked squares, regardless of occupancy. Empty on the pawn's promotion rank.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="square"/> is not a valid board square.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Bitboard GetPawnAttacks(Square square, bool isWhite) => GetPawnAttacks(square, PlayerColor.FromIsWhite(isWhite));

    /// <summary>Gets the diagonal attack squares of a pawn.</summary>
    /// <param name="square">The pawn's square.</param>
    /// <param name="color">The pawn's color.</param>
    /// <returns>The attacked squares, regardless of occupancy. Empty on the pawn's promotion rank.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="square"/> is not a valid board square.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Bitboard GetPawnAttacks(Square square, PlayerColor color)
    {
        ValidateSquare(square);
        return AttackTables.GetPawnAttacks(square, color);
    }

    /// <summary>Gets the combined diagonal attack squares of pawns of the same color.</summary>
    /// <param name="pawns">The squares occupied by the pawns.</param>
    /// <param name="isWhite"><see langword="true"/> for white pawns. Otherwise, the pawns are black.</param>
    /// <returns>The union of the attacked squares, regardless of occupancy. Pawns on their promotion rank contribute no attacks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Bitboard GetPawnAttacks(Bitboard pawns, bool isWhite) => GetPawnAttacks(pawns, PlayerColor.FromIsWhite(isWhite));

    /// <summary>Gets the combined diagonal attack squares of pawns of the same color.</summary>
    /// <param name="pawns">The squares occupied by the pawns.</param>
    /// <param name="color">The color of the pawns.</param>
    /// <returns>The union of the attacked squares, regardless of occupancy. Pawns on their promotion rank contribute no attacks.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Bitboard GetPawnAttacks(Bitboard pawns, PlayerColor color) => AttackGeneration.CalculatePawnAttacks(pawns, color);

    /// <summary>Gets the attack squares of a knight.</summary>
    /// <param name="square">The knight's square.</param>
    /// <returns>The attacked squares, regardless of occupancy.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="square"/> is not a valid board square.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Bitboard GetKnightAttacks(Square square)
    {
        ValidateSquare(square);
        return AttackTables.KnightAttacks[(int)square];
    }

    /// <summary>Gets the diagonal attack squares of a bishop.</summary>
    /// <param name="square">The bishop's square.</param>
    /// <param name="occupancy">The occupied squares of either color.</param>
    /// <returns>The attacked squares, including the first blocker on each ray and excluding the origin.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="square"/> is not a valid board square.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Bitboard GetBishopAttacks(Square square, Bitboard occupancy)
    {
        ValidateSquare(square);
        return MagicBitboards.GetBishopAttacks(square, occupancy);
    }

    /// <summary>Gets the rank and file attack squares of a rook.</summary>
    /// <param name="square">The rook's square.</param>
    /// <param name="occupancy">The occupied squares of either color.</param>
    /// <returns>The attacked squares, including the first blocker on each ray and excluding the origin.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="square"/> is not a valid board square.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Bitboard GetRookAttacks(Square square, Bitboard occupancy)
    {
        ValidateSquare(square);
        return MagicBitboards.GetRookAttacks(square, occupancy);
    }

    /// <summary>Gets the diagonal, rank, and file attack squares of a queen.</summary>
    /// <param name="square">The queen's square.</param>
    /// <param name="occupancy">The occupied squares of either color.</param>
    /// <returns>The attacked squares, including the first blocker on each ray and excluding the origin.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="square"/> is not a valid board square.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Bitboard GetQueenAttacks(Square square, Bitboard occupancy)
    {
        ValidateSquare(square);
        return MagicBitboards.GetQueenAttacks(square, occupancy);
    }

    /// <summary>Gets the adjacent attack squares of a king.</summary>
    /// <param name="square">The king's square.</param>
    /// <returns>The attacked squares, regardless of occupancy.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="square"/> is not a valid board square.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Bitboard GetKingAttacks(Square square)
    {
        ValidateSquare(square);
        return AttackTables.KingAttacks[(int)square];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void ValidateSquare(Square square)
    {
        if (!square.IsValid())
        {
            ThrowInvalidSquare(square);
        }
    }

    [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowInvalidSquare(Square square) => throw new ArgumentOutOfRangeException(nameof(square));
}
