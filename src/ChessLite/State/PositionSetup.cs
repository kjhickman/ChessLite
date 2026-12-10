using System.Diagnostics.CodeAnalysis;
using ChessLite.Movement;
using ChessLite.Primitives;

namespace ChessLite.State;

/// <summary>
/// Represents editable source data for a chess position.
/// A setup can be structurally invalid until it is validated and built.
/// </summary>
/// <remarks>
/// Validation protects the invariants required by move generation. It does not prove that a setup
/// is reachable from a legal game history. In particular, adjacent kings and a checked non-moving
/// side are not rejected solely for those conditions.
/// </remarks>
public sealed class PositionSetup
{
    private const ulong WhiteBackRank = 0xFFUL;
    private const ulong BlackBackRank = 0xFF00000000000000UL;
    private const ulong BackRanks = WhiteBackRank | BlackBackRank;
    private const byte KnownCastlingRights = (byte)(
        CastlingRights.WhiteKingside
        | CastlingRights.WhiteQueenside
        | CastlingRights.BlackKingside
        | CastlingRights.BlackQueenside);

    private PositionSetup()
    {
    }

    /// <summary>Gets or sets the white pawn bitboard.</summary>
    public Bitboard WhitePawns { get; set; }

    /// <summary>Gets or sets the white knight bitboard.</summary>
    public Bitboard WhiteKnights { get; set; }

    /// <summary>Gets or sets the white bishop bitboard.</summary>
    public Bitboard WhiteBishops { get; set; }

    /// <summary>Gets or sets the white rook bitboard.</summary>
    public Bitboard WhiteRooks { get; set; }

    /// <summary>Gets or sets the white queen bitboard.</summary>
    public Bitboard WhiteQueens { get; set; }

    /// <summary>Gets or sets the white king bitboard.</summary>
    public Bitboard WhiteKing { get; set; }

    /// <summary>Gets or sets the black pawn bitboard.</summary>
    public Bitboard BlackPawns { get; set; }

    /// <summary>Gets or sets the black knight bitboard.</summary>
    public Bitboard BlackKnights { get; set; }

    /// <summary>Gets or sets the black bishop bitboard.</summary>
    public Bitboard BlackBishops { get; set; }

    /// <summary>Gets or sets the black rook bitboard.</summary>
    public Bitboard BlackRooks { get; set; }

    /// <summary>Gets or sets the black queen bitboard.</summary>
    public Bitboard BlackQueens { get; set; }

    /// <summary>Gets or sets the black king bitboard.</summary>
    public Bitboard BlackKing { get; set; }

    /// <summary>Gets or sets a value indicating whether it is White's turn to move.</summary>
    public bool WhiteToMove { get; set; } = true;

    /// <summary>Gets or sets the castling rights.</summary>
    /// <remarks>
    /// A right is valid when the king of its color stands on its own back rank and the right's rook square holds
    /// a rook of that color on the same rank, on the h-file side of the king for a kingside right and on the a-file side
    /// for a queenside right. The king and the rooks need not stand on their standard squares, so a Chess960 position
    /// is set up by placing them and pointing the rook squares at the castling rooks.
    /// </remarks>
    public CastlingRights CastlingRights { get; set; }

    /// <summary>
    /// Gets or sets the square of the rook White castles kingside with. Defaults to <see cref="Square.h1"/>.
    /// Used only while <see cref="CastlingRights"/> contains <see cref="Primitives.CastlingRights.WhiteKingside"/>.
    /// </summary>
    public Square WhiteKingsideRook { get; set; } = Square.h1;

    /// <summary>
    /// Gets or sets the square of the rook White castles queenside with. Defaults to <see cref="Square.a1"/>.
    /// Used only while <see cref="CastlingRights"/> contains <see cref="Primitives.CastlingRights.WhiteQueenside"/>.
    /// </summary>
    public Square WhiteQueensideRook { get; set; } = Square.a1;

    /// <summary>
    /// Gets or sets the square of the rook Black castles kingside with. Defaults to <see cref="Square.h8"/>.
    /// Used only while <see cref="CastlingRights"/> contains <see cref="Primitives.CastlingRights.BlackKingside"/>.
    /// </summary>
    public Square BlackKingsideRook { get; set; } = Square.h8;

    /// <summary>
    /// Gets or sets the square of the rook Black castles queenside with. Defaults to <see cref="Square.a8"/>.
    /// Used only while <see cref="CastlingRights"/> contains <see cref="Primitives.CastlingRights.BlackQueenside"/>.
    /// </summary>
    public Square BlackQueensideRook { get; set; } = Square.a8;

    /// <summary>
    /// Gets or sets the raw FEN en passant target square.
    /// An adjacent pawn capable of capturing is not required.
    /// </summary>
    public Square EnPassantTarget { get; set; } = Square.None;

    /// <summary>Gets or sets the number of halfmoves since the last pawn move or capture.</summary>
    public int HalfmoveClock { get; set; }

    /// <summary>Gets or sets the fullmove number.</summary>
    public int FullmoveNumber { get; set; } = 1;

    /// <summary>Creates an editable setup for an empty board.</summary>
    /// <returns>An empty position setup with White to move.</returns>
    public static PositionSetup CreateEmpty() => new();

    /// <summary>Creates an editable setup for the standard starting position.</summary>
    /// <returns>The standard starting position setup.</returns>
    public static PositionSetup CreateInitial()
    {
        return new PositionSetup
        {
            WhitePawns = Constants.SecondRank,
            WhiteKnights = Bitboard.Mask(Square.b1) | Bitboard.Mask(Square.g1),
            WhiteBishops = Bitboard.Mask(Square.c1) | Bitboard.Mask(Square.f1),
            WhiteRooks = Bitboard.Mask(Square.a1) | Bitboard.Mask(Square.h1),
            WhiteQueens = Bitboard.Mask(Square.d1),
            WhiteKing = Bitboard.Mask(Square.e1),
            BlackPawns = Constants.SeventhRank,
            BlackKnights = Bitboard.Mask(Square.b8) | Bitboard.Mask(Square.g8),
            BlackBishops = Bitboard.Mask(Square.c8) | Bitboard.Mask(Square.f8),
            BlackRooks = Bitboard.Mask(Square.a8) | Bitboard.Mask(Square.h8),
            BlackQueens = Bitboard.Mask(Square.d8),
            BlackKing = Bitboard.Mask(Square.e8),
            CastlingRights = CastlingRights.WhiteKingside
                | CastlingRights.WhiteQueenside
                | CastlingRights.BlackKingside
                | CastlingRights.BlackQueenside,
        };
    }

    /// <summary>Gets the piece occupying the specified square.</summary>
    /// <param name="square">The square to inspect.</param>
    /// <returns>The piece on the square, or <see cref="PieceType.None"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="square"/> is invalid.</exception>
    public PieceType PieceAt(Square square)
    {
        if (!square.IsValid())
        {
            throw new ArgumentOutOfRangeException(nameof(square));
        }

        var mask = Bitboard.Mask(square);
        if ((WhitePawns & mask).IsNotEmpty()) return PieceType.WhitePawn;
        if ((WhiteKnights & mask).IsNotEmpty()) return PieceType.WhiteKnight;
        if ((WhiteBishops & mask).IsNotEmpty()) return PieceType.WhiteBishop;
        if ((WhiteRooks & mask).IsNotEmpty()) return PieceType.WhiteRook;
        if ((WhiteQueens & mask).IsNotEmpty()) return PieceType.WhiteQueen;
        if ((WhiteKing & mask).IsNotEmpty()) return PieceType.WhiteKing;
        if ((BlackPawns & mask).IsNotEmpty()) return PieceType.BlackPawn;
        if ((BlackKnights & mask).IsNotEmpty()) return PieceType.BlackKnight;
        if ((BlackBishops & mask).IsNotEmpty()) return PieceType.BlackBishop;
        if ((BlackRooks & mask).IsNotEmpty()) return PieceType.BlackRook;
        if ((BlackQueens & mask).IsNotEmpty()) return PieceType.BlackQueen;
        if ((BlackKing & mask).IsNotEmpty()) return PieceType.BlackKing;
        return PieceType.None;
    }

    /// <summary>Places a piece on a square, replacing any piece already there.</summary>
    /// <param name="square">The square to edit.</param>
    /// <param name="pieceType">The piece to place, or <see cref="PieceType.None"/> to clear the square.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="square"/> or <paramref name="pieceType"/> is invalid.</exception>
    public void SetPiece(Square square, PieceType pieceType)
    {
        if (!square.IsValid())
        {
            throw new ArgumentOutOfRangeException(nameof(square));
        }
        if (pieceType is < PieceType.None or > PieceType.BlackKing)
        {
            throw new ArgumentOutOfRangeException(nameof(pieceType));
        }

        ClearSquare(square);
        var mask = Bitboard.Mask(square);
        switch (pieceType)
        {
            case PieceType.None: break;
            case PieceType.WhitePawn: WhitePawns |= mask; break;
            case PieceType.WhiteKnight: WhiteKnights |= mask; break;
            case PieceType.WhiteBishop: WhiteBishops |= mask; break;
            case PieceType.WhiteRook: WhiteRooks |= mask; break;
            case PieceType.WhiteQueen: WhiteQueens |= mask; break;
            case PieceType.WhiteKing: WhiteKing |= mask; break;
            case PieceType.BlackPawn: BlackPawns |= mask; break;
            case PieceType.BlackKnight: BlackKnights |= mask; break;
            case PieceType.BlackBishop: BlackBishops |= mask; break;
            case PieceType.BlackRook: BlackRooks |= mask; break;
            case PieceType.BlackQueen: BlackQueens |= mask; break;
            case PieceType.BlackKing: BlackKing |= mask; break;
            default: throw new ArgumentOutOfRangeException(nameof(pieceType));
        }
    }

    /// <summary>Clears the specified square.</summary>
    /// <param name="square">The square to clear.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="square"/> is invalid.</exception>
    public void ClearSquare(Square square)
    {
        if (!square.IsValid())
        {
            throw new ArgumentOutOfRangeException(nameof(square));
        }

        var inverseMask = ~Bitboard.Mask(square);
        WhitePawns &= inverseMask;
        WhiteKnights &= inverseMask;
        WhiteBishops &= inverseMask;
        WhiteRooks &= inverseMask;
        WhiteQueens &= inverseMask;
        WhiteKing &= inverseMask;
        BlackPawns &= inverseMask;
        BlackKnights &= inverseMask;
        BlackBishops &= inverseMask;
        BlackRooks &= inverseMask;
        BlackQueens &= inverseMask;
        BlackKing &= inverseMask;
    }

    /// <summary>Validates the setup's source-data invariants without constructing a position.</summary>
    /// <returns>All source-data errors found in the setup.</returns>
    public PositionValidationError Validate()
    {
        var errors = PositionValidationError.None;
        var whiteKingCount = WhiteKing.Count();
        var blackKingCount = BlackKing.Count();
        if (whiteKingCount == 0) errors |= PositionValidationError.MissingWhiteKing;
        if (blackKingCount == 0) errors |= PositionValidationError.MissingBlackKing;
        if (whiteKingCount > 1) errors |= PositionValidationError.MultipleWhiteKings;
        if (blackKingCount > 1) errors |= PositionValidationError.MultipleBlackKings;

        if (HasOverlappingPieces()) errors |= PositionValidationError.OverlappingPieces;
        if (!HasValidPieceCounts()) errors |= PositionValidationError.InvalidPieceCounts;
        if (((WhitePawns | BlackPawns) & BackRanks).IsNotEmpty()) errors |= PositionValidationError.PawnsOnBackRank;
        if (!HasValidCastlingRights()) errors |= PositionValidationError.InvalidCastlingRights;
        if (!HasValidEnPassantTarget()) errors |= PositionValidationError.InvalidEnPassantTarget;
        if (HalfmoveClock < 0) errors |= PositionValidationError.InvalidHalfmoveClock;
        if (FullmoveNumber < 1) errors |= PositionValidationError.InvalidFullmoveNumber;
        return errors;
    }

    /// <summary>Builds a playable position after validating this setup and its legal-move capacity.</summary>
    /// <returns>A new playable position.</returns>
    /// <exception cref="PositionValidationException">Thrown when the setup is structurally invalid.</exception>
    public Position Build()
    {
        if (!TryBuild(out var position, out var errors))
        {
            throw new PositionValidationException(errors);
        }

        return position;
    }

    /// <summary>Attempts to validate and build a playable position within the supported legal-move capacity.</summary>
    /// <param name="position">The new position when validation succeeds; otherwise, <see langword="null"/>.</param>
    /// <param name="errors">All structural errors found in the setup.</param>
    /// <returns><see langword="true"/> when the position was built; otherwise, <see langword="false"/>.</returns>
    public bool TryBuild(
        [NotNullWhen(true)] out Position? position,
        out PositionValidationError errors)
    {
        errors = Validate();
        if (errors != PositionValidationError.None)
        {
            position = null;
            return false;
        }

        position = BuildUnchecked();
        Span<Move> legalMoves = stackalloc Move[MoveGeneration.MaxPseudoLegalMoves];
        if (MoveGeneration.GenerateLegalMoves(position, legalMoves) > MoveGeneration.MaxLegalMoves)
        {
            errors = PositionValidationError.TooManyLegalMoves;
            position = null;
            return false;
        }

        return true;
    }

    internal Position BuildUnchecked()
    {
        var position = new Position(initializeStartingPosition: false);
        position.Initialize(this);
        return position;
    }

    private bool HasOverlappingPieces()
    {
        Bitboard occupied = 0;
        return AddAndIntersects(ref occupied, WhitePawns)
            || AddAndIntersects(ref occupied, WhiteKnights)
            || AddAndIntersects(ref occupied, WhiteBishops)
            || AddAndIntersects(ref occupied, WhiteRooks)
            || AddAndIntersects(ref occupied, WhiteQueens)
            || AddAndIntersects(ref occupied, WhiteKing)
            || AddAndIntersects(ref occupied, BlackPawns)
            || AddAndIntersects(ref occupied, BlackKnights)
            || AddAndIntersects(ref occupied, BlackBishops)
            || AddAndIntersects(ref occupied, BlackRooks)
            || AddAndIntersects(ref occupied, BlackQueens)
            || AddAndIntersects(ref occupied, BlackKing);
    }

    private bool HasValidPieceCounts()
    {
        return HasValidPieceCounts(WhitePawns, WhiteKnights, WhiteBishops, WhiteRooks, WhiteQueens)
            && HasValidPieceCounts(BlackPawns, BlackKnights, BlackBishops, BlackRooks, BlackQueens);
    }

    private static bool HasValidPieceCounts(
        Bitboard pawns,
        Bitboard knights,
        Bitboard bishops,
        Bitboard rooks,
        Bitboard queens)
    {
        var pawnCount = pawns.Count();
        var minimumPromotions = Math.Max(0, knights.Count() - 2)
            + Math.Max(0, bishops.Count() - 2)
            + Math.Max(0, rooks.Count() - 2)
            + Math.Max(0, queens.Count() - 1);
        return pawnCount <= 8 && minimumPromotions <= 8 - pawnCount;
    }

    private bool HasValidCastlingRights()
    {
        if (((byte)CastlingRights & ~KnownCastlingRights) != 0)
        {
            return false;
        }

        return HasValidCastlingRook(CastlingRights.WhiteKingside, WhiteKing, WhiteRooks, WhiteKingsideRook, WhiteBackRank)
            && HasValidCastlingRook(CastlingRights.WhiteQueenside, WhiteKing, WhiteRooks, WhiteQueensideRook, WhiteBackRank)
            && HasValidCastlingRook(CastlingRights.BlackKingside, BlackKing, BlackRooks, BlackKingsideRook, BlackBackRank)
            && HasValidCastlingRook(CastlingRights.BlackQueenside, BlackKing, BlackRooks, BlackQueensideRook, BlackBackRank);
    }

    private bool HasValidCastlingRook(CastlingRights right, Bitboard king, Bitboard rooks, Square rook, Bitboard backRank)
    {
        if (!CastlingRights.Contains(right))
        {
            return true;
        }
        if (!rook.IsValid() || !(rooks & backRank).Intersects(rook))
        {
            return false;
        }

        var rookMask = Bitboard.Mask(rook);
        Bitboard lowerFiles = rookMask - 1;
        var isKingside = right is CastlingRights.WhiteKingside or CastlingRights.BlackKingside;
        var kingFiles = isKingside ? lowerFiles : ~(lowerFiles | rookMask);
        return (king & backRank & kingFiles).IsNotEmpty();
    }

    private bool HasValidEnPassantTarget()
    {
        if (EnPassantTarget == Square.None)
        {
            return true;
        }
        if (!EnPassantTarget.IsValid() || HalfmoveClock != 0)
        {
            return false;
        }

        var expectedRank = WhiteToMove ? 5 : 2;
        if (EnPassantTarget.GetRank() != expectedRank)
        {
            return false;
        }

        var occupied = GetOccupied();
        var pushedTo = WhiteToMove ? EnPassantTarget - 8 : EnPassantTarget + 8;
        var pushedFrom = WhiteToMove ? EnPassantTarget + 8 : EnPassantTarget - 8;
        var movedPawns = WhiteToMove ? BlackPawns : WhitePawns;
        return !occupied.Intersects(EnPassantTarget)
            && movedPawns.Intersects(pushedTo)
            && !occupied.Intersects(pushedFrom);
    }

    private Bitboard GetOccupied()
    {
        return WhitePawns | WhiteKnights | WhiteBishops | WhiteRooks | WhiteQueens | WhiteKing
            | BlackPawns | BlackKnights | BlackBishops | BlackRooks | BlackQueens | BlackKing;
    }

    private static bool AddAndIntersects(ref Bitboard occupied, Bitboard pieces)
    {
        var intersects = (occupied & pieces).IsNotEmpty();
        occupied |= pieces;
        return intersects;
    }
}
