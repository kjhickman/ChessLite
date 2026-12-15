using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using ChessLite.Primitives;

namespace ChessLite.State;

[InlineArray(Length)]
internal struct PieceBitboards
{
    private const int Length = 16;

    private Bitboard _first;

    [UnscopedRef]
    internal ref Bitboard this[PieceType piece]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => ref Unsafe.Add(ref _first, (int)piece & (Length - 1));
    }

    internal readonly Bitboard this[PlayerColor color, PieceKind kind]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Unsafe.Add(ref Unsafe.AsRef(in _first), (int)PieceType.Of(color, kind));
    }

    internal readonly Bitboard Occupied
    {
        get
        {
            Bitboard occupied = 0;
            for (var piece = PieceType.WhitePawn; piece <= PieceType.BlackKing; piece++)
            {
                occupied |= this[(int)piece];
            }

            return occupied;
        }
    }

    internal readonly bool HasOverlap
    {
        get
        {
            Bitboard occupied = 0;
            for (var piece = PieceType.WhitePawn; piece <= PieceType.BlackKing; piece++)
            {
                var pieces = this[(int)piece];
                if (occupied.Intersects(pieces))
                {
                    return true;
                }

                occupied |= pieces;
            }

            return false;
        }
    }

    internal readonly bool HasSamePlacement(in PieceBitboards other)
    {
        for (var piece = PieceType.WhitePawn; piece <= PieceType.BlackKing; piece++)
        {
            if (this[(int)piece] != other[(int)piece])
            {
                return false;
            }
        }

        return true;
    }

    internal readonly PieceType PieceAt(Square square)
    {
        for (var piece = PieceType.WhitePawn; piece <= PieceType.BlackKing; piece++)
        {
            if (this[(int)piece].Intersects(square))
            {
                return piece;
            }
        }

        return PieceType.None;
    }

    internal void ClearSquare(Square square)
    {
        var inverseMask = ~Bitboard.Mask(square);
        for (var piece = PieceType.WhitePawn; piece <= PieceType.BlackKing; piece++)
        {
            this[(int)piece] &= inverseMask;
        }
    }
}
