using System.Numerics;
using ChessLite.Primitives;

namespace ChessLite.Movement;

/// <summary>Describes the piece changes caused by making or undoing a move.</summary>
/// <remarks>
/// To update a board indexed by square, apply <see cref="Removed"/> before <see cref="Added"/>.
/// In a nonempty delta, the first entry in each list represents the primary moving piece, even for castling and promotions.
/// Each entry has a valid board square and a nonempty colored piece type.
/// A null move has an empty delta. The delta does not include changes to other position state, such as the side to move.
/// </remarks>
public readonly struct MoveDelta : IEquatable<MoveDelta>
{
    private readonly ulong _packed;

    private MoveDelta(ulong packed) => _packed = packed;

    /// <summary>Gets the delta with no piece changes, which is also the default value.</summary>
    public static MoveDelta Empty => default;

    /// <summary>Gets the pieces to remove from their squares.</summary>
    public SquarePieceList Removed => new((uint)_packed);

    /// <summary>Gets the pieces to add to their squares.</summary>
    public SquarePieceList Added => new((uint)(_packed >> 32));

    /// <summary>Gets a value indicating whether the delta has no piece changes.</summary>
    public bool IsEmpty => _packed == 0;

    /// <summary>Gets the lists of removed and added pieces.</summary>
    /// <param name="removed">The pieces to remove.</param>
    /// <param name="added">The pieces to add.</param>
    public void Deconstruct(out SquarePieceList removed, out SquarePieceList added)
    {
        removed = Removed;
        added = Added;
    }

    /// <inheritdoc />
    public bool Equals(MoveDelta other) => _packed == other._packed;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is MoveDelta other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => _packed.GetHashCode();

    /// <summary>Returns a string with the removed and added pieces.</summary>
    public override string ToString() => $"Removed: {Removed}, Added: {Added}";

    /// <summary>Determines whether two deltas have the same removed and added pieces in the same order.</summary>
    public static bool operator ==(MoveDelta left, MoveDelta right) => left.Equals(right);

    /// <summary>Determines whether two deltas differ in removed pieces, added pieces, or list order.</summary>
    public static bool operator !=(MoveDelta left, MoveDelta right) => !(left == right);

    /// <summary>Gets the piece changes caused by making a legal move.</summary>
    /// <param name="move">A legal move as move generation or <see cref="Game.LastMove"/> reports it.</param>
    /// <returns>The piece changes of the move, or <see cref="Empty"/> for <see cref="Move.NullMove"/>.</returns>
    /// <remarks>
    /// Reads only the move, so the move must carry what the position decided: its kind, its captured piece,
    /// and for a castle the square of the castling rook. A move built by hand can lack these.
    /// Take the move from a legal move writer, from <see cref="Game.TryGetLegalMove"/>, or from <see cref="Game.LastMove"/>.
    /// </remarks>
    public static MoveDelta From(Move move)
    {
        if (move == Move.NullMove)
        {
            return Empty;
        }

        var from = SquarePiece.Pack(move.From, move.PieceType);
        var to = SquarePiece.Pack(move.To, move.PlacedPieceType);
        uint removed;
        uint added;
        if (move.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle)
        {
            var rook = move.PieceType == PieceType.WhiteKing ? PieceType.WhiteRook : PieceType.BlackRook;
            var (rookFrom, rookTo) = move.GetCastlingRookSquares();
            removed = SquarePieceList.PackTwo(from, SquarePiece.Pack(rookFrom, rook));
            added = SquarePieceList.PackTwo(to, SquarePiece.Pack(rookTo, rook));
        }
        else
        {
            removed = move.IsCapture
                ? SquarePieceList.PackTwo(from, SquarePiece.Pack(move.CaptureSquare, move.CapturedPieceType))
                : SquarePieceList.PackOne(from);
            added = SquarePieceList.PackOne(to);
        }

        return new MoveDelta(((ulong)added << 32) | removed);
    }

    /// <summary>Gets the piece changes that undo this delta.</summary>
    /// <returns>A delta that removes the pieces this delta adds and adds the pieces this delta removes.</returns>
    public MoveDelta Reverse() => new(BitOperations.RotateRight(_packed, 32));
}
