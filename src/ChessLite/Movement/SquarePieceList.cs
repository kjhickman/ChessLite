using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace ChessLite.Movement;

/// <summary>Represents an ordered list of up to two pieces on board squares.</summary>
/// <remarks>Supports indexed access, list patterns, and allocation-free <c>foreach</c> iteration.</remarks>
public readonly struct SquarePieceList : IEquatable<SquarePieceList>
{
    private const int CountOffset = 2 * SquarePiece.BitWidth;
    private const uint EntriesMask = (1u << CountOffset) - 1;
    private readonly uint _packed;

    internal SquarePieceList(uint packed) => _packed = packed;

    internal static uint PackOne(ushort first) => (1u << CountOffset) | first;

    internal static uint PackTwo(ushort first, ushort second) =>
        (2u << CountOffset) | ((uint)second << SquarePiece.BitWidth) | first;

    /// <summary>Gets the empty list, which is also the default value.</summary>
    public static SquarePieceList Empty => default;

    /// <summary>Gets the number of entries in the list.</summary>
    public int Count => (int)(_packed >> CountOffset);

    /// <summary>Gets the entry at the specified zero-based index.</summary>
    /// <param name="index">The zero-based index of the entry.</param>
    /// <exception cref="ArgumentOutOfRangeException">The index is negative or at least <see cref="Count"/>.</exception>
    public SquarePiece this[int index]
    {
        get
        {
            if ((uint)index >= (uint)Count)
            {
                ThrowIndexOutOfRange(index);
            }

            return new SquarePiece((ushort)((_packed >> (index * SquarePiece.BitWidth)) & SquarePiece.EntryMask));
        }
    }

    [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowIndexOutOfRange(int index) => throw new ArgumentOutOfRangeException(nameof(index));

    /// <summary>Returns an enumerator that iterates over entries in list order.</summary>
    public Enumerator GetEnumerator() => new(_packed);

    /// <inheritdoc />
    public bool Equals(SquarePieceList other) => _packed == other._packed;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is SquarePieceList other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => (int)_packed;

    /// <summary>Returns a string with the entries in list order.</summary>
    public override string ToString() => Count switch
    {
        0 => "[]",
        1 => $"[{this[0]}]",
        _ => $"[{this[0]}, {this[1]}]",
    };

    /// <summary>Determines whether two lists contain the same entries in the same order.</summary>
    public static bool operator ==(SquarePieceList left, SquarePieceList right) => left.Equals(right);

    /// <summary>Determines whether two lists differ in entries or order.</summary>
    public static bool operator !=(SquarePieceList left, SquarePieceList right) => !(left == right);

    /// <summary>Iterates over a <see cref="SquarePieceList"/> without allocating.</summary>
    public struct Enumerator
    {
        private uint _remaining;
        private SquarePiece _current;

        internal Enumerator(uint packed)
        {
            _remaining = packed & EntriesMask;
            _current = default;
        }

        /// <summary>Gets the entry at the current position of the enumerator.</summary>
        /// <remarks>Read this property only after <see cref="MoveNext"/> returns <see langword="true"/>.</remarks>
        public readonly SquarePiece Current => _current;

        /// <summary>Advances to the next entry.</summary>
        /// <returns><see langword="true"/> if another entry exists. Otherwise, <see langword="false"/>.</returns>
        public bool MoveNext()
        {
            if (_remaining == 0)
            {
                return false;
            }

            _current = new SquarePiece((ushort)(_remaining & SquarePiece.EntryMask));
            _remaining >>= SquarePiece.BitWidth;
            return true;
        }
    }
}
