using ChessLite.Primitives;

namespace ChessLite.Movement;

/// <summary>Represents a colored piece on a board square.</summary>
/// <remarks>The default value has <see cref="Primitives.Square.None"/> and <see cref="Primitives.PieceType.None"/>.</remarks>
public readonly struct SquarePiece : IEquatable<SquarePiece>
{
    private const int SquareBitWidth = 7;
    private const int SquareMask = (1 << SquareBitWidth) - 1;
    internal const int BitWidth = SquareBitWidth + 4;
    internal const uint EntryMask = (1u << BitWidth) - 1;

    private readonly ushort _packed;

    internal SquarePiece(ushort packed) => _packed = packed;

    internal static ushort Pack(Square square, PieceType pieceType) =>
        (ushort)(((int)square + 1) | ((int)pieceType << SquareBitWidth));

    /// <summary>Gets the square of the piece.</summary>
    public Square Square => (Square)((_packed & SquareMask) - 1);

    /// <summary>Gets the type and color of the piece.</summary>
    public PieceType PieceType => (PieceType)(_packed >> SquareBitWidth);

    /// <summary>Gets the square and piece type of this entry.</summary>
    /// <param name="square">The square of the piece.</param>
    /// <param name="pieceType">The type and color of the piece.</param>
    public void Deconstruct(out Square square, out PieceType pieceType)
    {
        square = Square;
        pieceType = PieceType;
    }

    /// <inheritdoc />
    public bool Equals(SquarePiece other) => _packed == other._packed;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is SquarePiece other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => _packed;

    /// <summary>Returns the square and piece type as a string.</summary>
    public override string ToString() => $"{Square}: {PieceType}";

    /// <summary>Determines whether two entries have the same square and piece type.</summary>
    public static bool operator ==(SquarePiece left, SquarePiece right) => left.Equals(right);

    /// <summary>Determines whether two entries differ in square or piece type.</summary>
    public static bool operator !=(SquarePiece left, SquarePiece right) => !(left == right);
}
