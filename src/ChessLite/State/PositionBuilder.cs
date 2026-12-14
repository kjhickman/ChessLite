using System.Diagnostics.CodeAnalysis;
using ChessLite.Movement;
using ChessLite.Primitives;

namespace ChessLite.State;

/// <summary>
/// Builds a playable <see cref="Position"/> from editable source data.
/// A builder can be structurally invalid until it is validated and built.
/// </summary>
/// <remarks>
/// <para>
/// Every <c>Set</c> method and <see cref="ClearSquare"/> returns this builder, so edits chain:
/// <c>PositionBuilder.CreateEmpty().SetPiece(Square.e1, PieceType.WhiteKing).SetPiece(Square.e8, PieceType.BlackKing).Build()</c>.
/// </para>
/// <para>
/// Validation protects the invariants required by move generation. It does not prove that a position
/// is reachable from a legal game history. In particular, adjacent kings and a checked non-moving
/// side are not rejected solely for those conditions.
/// </para>
/// </remarks>
public sealed class PositionBuilder
{
    private PieceBitboards _pieces;

    private PositionBuilder()
    {
    }

    internal ref PieceBitboards Pieces => ref _pieces;

    /// <summary>Gets the white pawn bitboard.</summary>
    public Bitboard WhitePawns => _pieces[PieceType.WhitePawn];

    /// <summary>Gets the white knight bitboard.</summary>
    public Bitboard WhiteKnights => _pieces[PieceType.WhiteKnight];

    /// <summary>Gets the white bishop bitboard.</summary>
    public Bitboard WhiteBishops => _pieces[PieceType.WhiteBishop];

    /// <summary>Gets the white rook bitboard.</summary>
    public Bitboard WhiteRooks => _pieces[PieceType.WhiteRook];

    /// <summary>Gets the white queen bitboard.</summary>
    public Bitboard WhiteQueens => _pieces[PieceType.WhiteQueen];

    /// <summary>Gets the white king bitboard.</summary>
    public Bitboard WhiteKing => _pieces[PieceType.WhiteKing];

    /// <summary>Gets the black pawn bitboard.</summary>
    public Bitboard BlackPawns => _pieces[PieceType.BlackPawn];

    /// <summary>Gets the black knight bitboard.</summary>
    public Bitboard BlackKnights => _pieces[PieceType.BlackKnight];

    /// <summary>Gets the black bishop bitboard.</summary>
    public Bitboard BlackBishops => _pieces[PieceType.BlackBishop];

    /// <summary>Gets the black rook bitboard.</summary>
    public Bitboard BlackRooks => _pieces[PieceType.BlackRook];

    /// <summary>Gets the black queen bitboard.</summary>
    public Bitboard BlackQueens => _pieces[PieceType.BlackQueen];

    /// <summary>Gets the black king bitboard.</summary>
    public Bitboard BlackKing => _pieces[PieceType.BlackKing];

    /// <summary>Gets the side whose turn it is to move. Defaults to <see cref="PlayerColor.White"/>.</summary>
    public PlayerColor SideToMove { get; private set; }

    /// <summary>Gets the castling rights.</summary>
    /// <remarks>
    /// A right is valid when the king of its color stands on its own back rank and the right's rook square holds
    /// a rook of that color on the same rank, on the h-file side of the king for a kingside right and on the a-file side
    /// for a queenside right. The king and the rooks need not stand on their standard squares, so a Chess960 position
    /// is set up by placing them and pointing the rook squares at the castling rooks with <see cref="SetCastlingRook"/>.
    /// </remarks>
    public CastlingRights CastlingRights { get; private set; }

    /// <summary>
    /// Gets the square of the rook White castles kingside with. Defaults to <see cref="Square.h1"/>.
    /// Used only while <see cref="CastlingRights"/> contains <see cref="Primitives.CastlingRights.WhiteKingside"/>.
    /// </summary>
    public Square WhiteKingsideRook { get; private set; } = Square.h1;

    /// <summary>
    /// Gets the square of the rook White castles queenside with. Defaults to <see cref="Square.a1"/>.
    /// Used only while <see cref="CastlingRights"/> contains <see cref="Primitives.CastlingRights.WhiteQueenside"/>.
    /// </summary>
    public Square WhiteQueensideRook { get; private set; } = Square.a1;

    /// <summary>
    /// Gets the square of the rook Black castles kingside with. Defaults to <see cref="Square.h8"/>.
    /// Used only while <see cref="CastlingRights"/> contains <see cref="Primitives.CastlingRights.BlackKingside"/>.
    /// </summary>
    public Square BlackKingsideRook { get; private set; } = Square.h8;

    /// <summary>
    /// Gets the square of the rook Black castles queenside with. Defaults to <see cref="Square.a8"/>.
    /// Used only while <see cref="CastlingRights"/> contains <see cref="Primitives.CastlingRights.BlackQueenside"/>.
    /// </summary>
    public Square BlackQueensideRook { get; private set; } = Square.a8;

    /// <summary>
    /// Gets the raw FEN en passant target square, or <see cref="Square.None"/> when there is none.
    /// An adjacent pawn capable of capturing is not required.
    /// </summary>
    public Square EnPassantTarget { get; private set; } = Square.None;

    /// <summary>Gets the number of halfmoves since the last pawn move or capture.</summary>
    public int HalfmoveClock { get; private set; }

    /// <summary>Gets the fullmove number.</summary>
    public int FullmoveNumber { get; private set; } = 1;

    /// <summary>Creates a builder for an empty board.</summary>
    /// <returns>A builder for an empty board with White to move.</returns>
    public static PositionBuilder CreateEmpty() => new();

    /// <summary>Creates a builder for the standard starting position.</summary>
    /// <returns>A builder for the standard starting position.</returns>
    public static PositionBuilder CreateInitial()
    {
        ReadOnlySpan<PieceKind> backRank =
        [
            PieceKind.Rook, PieceKind.Knight, PieceKind.Bishop, PieceKind.Queen,
            PieceKind.King, PieceKind.Bishop, PieceKind.Knight, PieceKind.Rook,
        ];
        var builder = new PositionBuilder().SetCastlingRights(CastlingLayout.AllRights);
        for (var file = 0; file < backRank.Length; file++)
        {
            builder._pieces[PieceType.Of(PlayerColor.White, backRank[file])] |= Bitboard.Mask(SquareExtensions.FromRankFile(0, file));
            builder._pieces[PieceType.Of(PlayerColor.Black, backRank[file])] |= Bitboard.Mask(SquareExtensions.FromRankFile(7, file));
        }

        builder._pieces[PieceType.WhitePawn] = Constants.Rank2;
        builder._pieces[PieceType.BlackPawn] = Constants.Rank7;
        return builder;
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

        return _pieces.PieceAt(square);
    }

    /// <summary>Places a piece on a square, replacing any piece already there.</summary>
    /// <param name="square">The square to edit.</param>
    /// <param name="pieceType">The piece to place, or <see cref="PieceType.None"/> to clear the square.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="square"/> or <paramref name="pieceType"/> is invalid.</exception>
    public PositionBuilder SetPiece(Square square, PieceType pieceType)
    {
        if (!square.IsValid())
        {
            throw new ArgumentOutOfRangeException(nameof(square));
        }
        if (pieceType is < PieceType.None or > PieceType.BlackKing)
        {
            throw new ArgumentOutOfRangeException(nameof(pieceType));
        }

        _pieces.ClearSquare(square);
        if (pieceType != PieceType.None)
        {
            _pieces[pieceType] |= Bitboard.Mask(square);
        }

        return this;
    }

    /// <summary>Clears the specified square.</summary>
    /// <param name="square">The square to clear.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="square"/> is invalid.</exception>
    public PositionBuilder ClearSquare(Square square)
    {
        if (!square.IsValid())
        {
            throw new ArgumentOutOfRangeException(nameof(square));
        }

        _pieces.ClearSquare(square);
        return this;
    }

    /// <summary>Replaces the squares that hold the specified piece type.</summary>
    /// <param name="pieceType">The piece type to place.</param>
    /// <param name="squares">Every square the piece type occupies.</param>
    /// <returns>This builder.</returns>
    /// <remarks>
    /// Other piece types keep their squares, so a square can hold two pieces until <see cref="Validate"/> reports it.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="pieceType"/> is <see cref="PieceType.None"/> or invalid.
    /// </exception>
    public PositionBuilder SetPieceBitboard(PieceType pieceType, Bitboard squares)
    {
        if (pieceType is < PieceType.WhitePawn or > PieceType.BlackKing)
        {
            throw new ArgumentOutOfRangeException(nameof(pieceType));
        }

        _pieces[pieceType] = squares;
        return this;
    }

    /// <summary>Sets the side whose turn it is to move.</summary>
    /// <param name="sideToMove">The side to move.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="sideToMove"/> is neither White nor Black.</exception>
    public PositionBuilder SetSideToMove(PlayerColor sideToMove)
    {
        if (sideToMove is not (PlayerColor.White or PlayerColor.Black))
        {
            throw new ArgumentOutOfRangeException(nameof(sideToMove));
        }

        SideToMove = sideToMove;
        return this;
    }

    /// <summary>Replaces the castling rights.</summary>
    /// <param name="castlingRights">The castling rights. <see cref="CastlingRights"/> describes when a right is valid.</param>
    /// <returns>This builder.</returns>
    public PositionBuilder SetCastlingRights(CastlingRights castlingRights)
    {
        CastlingRights = castlingRights;
        return this;
    }

    /// <summary>Sets the square of the rook that castles with the specified right.</summary>
    /// <param name="right">
    /// Exactly one of <see cref="Primitives.CastlingRights.WhiteKingside"/>,
    /// <see cref="Primitives.CastlingRights.WhiteQueenside"/>, <see cref="Primitives.CastlingRights.BlackKingside"/>,
    /// or <see cref="Primitives.CastlingRights.BlackQueenside"/>.
    /// </param>
    /// <param name="rook">The rook's square. Used only while <see cref="CastlingRights"/> contains <paramref name="right"/>.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="right"/> is not exactly one castling right.</exception>
    public PositionBuilder SetCastlingRook(CastlingRights right, Square rook)
    {
        switch (right)
        {
            case CastlingRights.WhiteKingside: WhiteKingsideRook = rook; break;
            case CastlingRights.WhiteQueenside: WhiteQueensideRook = rook; break;
            case CastlingRights.BlackKingside: BlackKingsideRook = rook; break;
            case CastlingRights.BlackQueenside: BlackQueensideRook = rook; break;
            default: throw new ArgumentOutOfRangeException(nameof(right));
        }

        return this;
    }

    /// <summary>Sets the raw FEN en passant target square.</summary>
    /// <param name="enPassantTarget">The square a pawn skipped with a double push, or <see cref="Square.None"/>.</param>
    /// <returns>This builder.</returns>
    public PositionBuilder SetEnPassantTarget(Square enPassantTarget)
    {
        EnPassantTarget = enPassantTarget;
        return this;
    }

    /// <summary>Sets the number of halfmoves since the last pawn move or capture.</summary>
    /// <param name="halfmoveClock">The halfmove clock.</param>
    /// <returns>This builder.</returns>
    public PositionBuilder SetHalfmoveClock(int halfmoveClock)
    {
        HalfmoveClock = halfmoveClock;
        return this;
    }

    /// <summary>Sets the fullmove number.</summary>
    /// <param name="fullmoveNumber">The fullmove number.</param>
    /// <returns>This builder.</returns>
    public PositionBuilder SetFullmoveNumber(int fullmoveNumber)
    {
        FullmoveNumber = fullmoveNumber;
        return this;
    }

    /// <summary>Validates the builder's source-data invariants without constructing a position.</summary>
    /// <returns>All source-data errors found in the builder.</returns>
    public PositionValidationError Validate()
    {
        var errors = PositionValidationError.None;
        var whiteKingCount = WhiteKing.Count();
        var blackKingCount = BlackKing.Count();
        if (whiteKingCount == 0) errors |= PositionValidationError.MissingWhiteKing;
        if (blackKingCount == 0) errors |= PositionValidationError.MissingBlackKing;
        if (whiteKingCount > 1) errors |= PositionValidationError.MultipleWhiteKings;
        if (blackKingCount > 1) errors |= PositionValidationError.MultipleBlackKings;

        if (_pieces.HasOverlap) errors |= PositionValidationError.OverlappingPieces;
        if (!HasValidPieceCounts()) errors |= PositionValidationError.InvalidPieceCounts;
        if (((WhitePawns | BlackPawns) & (Constants.Rank1 | Constants.Rank8)).IsNotEmpty()) errors |= PositionValidationError.PawnsOnBackRank;
        if (!HasValidCastlingRights()) errors |= PositionValidationError.InvalidCastlingRights;
        if (!HasValidEnPassantTarget()) errors |= PositionValidationError.InvalidEnPassantTarget;
        if (HalfmoveClock < 0) errors |= PositionValidationError.InvalidHalfmoveClock;
        if (FullmoveNumber < 1) errors |= PositionValidationError.InvalidFullmoveNumber;
        return errors;
    }

    /// <summary>Builds a playable position after validating this builder and its legal-move capacity.</summary>
    /// <returns>A new playable position.</returns>
    /// <exception cref="PositionValidationException">Thrown when the builder is structurally invalid.</exception>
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
    /// <param name="errors">All structural errors found in the builder.</param>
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
        if (MoveGeneration.GenerateLegalMoves(position, legalMoves) > Move.MaxLegalMoves)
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

    private bool HasValidPieceCounts()
    {
        return HasValidPieceCounts(PlayerColor.White) && HasValidPieceCounts(PlayerColor.Black);
    }

    private bool HasValidPieceCounts(PlayerColor color)
    {
        var pawnCount = _pieces[color, PieceKind.Pawn].Count();
        var minimumPromotions = Math.Max(0, _pieces[color, PieceKind.Knight].Count() - 2)
            + Math.Max(0, _pieces[color, PieceKind.Bishop].Count() - 2)
            + Math.Max(0, _pieces[color, PieceKind.Rook].Count() - 2)
            + Math.Max(0, _pieces[color, PieceKind.Queen].Count() - 1);
        return pawnCount <= 8 && minimumPromotions <= 8 - pawnCount;
    }

    private bool HasValidCastlingRights()
    {
        if ((CastlingRights & ~CastlingLayout.AllRights) != CastlingRights.None)
        {
            return false;
        }

        return HasValidCastlingRook(CastlingRights.WhiteKingside, WhiteKingsideRook)
            && HasValidCastlingRook(CastlingRights.WhiteQueenside, WhiteQueensideRook)
            && HasValidCastlingRook(CastlingRights.BlackKingside, BlackKingsideRook)
            && HasValidCastlingRook(CastlingRights.BlackQueenside, BlackQueensideRook);
    }

    private bool HasValidCastlingRook(CastlingRights right, Square rook)
    {
        if (!CastlingRights.Contains(right))
        {
            return true;
        }

        var color = PlayerColor.FromIsWhite(CastlingLayout.WhiteRights.Contains(right));
        Bitboard backRank = color == PlayerColor.White ? Constants.Rank1 : Constants.Rank8;
        if (!rook.IsValid() || !(_pieces[color, PieceKind.Rook] & backRank).Intersects(rook))
        {
            return false;
        }

        var rookMask = Bitboard.Mask(rook);
        Bitboard lowerFiles = rookMask - 1;
        var isKingside = right is CastlingRights.WhiteKingside or CastlingRights.BlackKingside;
        var kingFiles = isKingside ? lowerFiles : ~(lowerFiles | rookMask);
        return (_pieces[color, PieceKind.King] & backRank & kingFiles).IsNotEmpty();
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

        var expectedRank = SideToMove == PlayerColor.White ? 5 : 2;
        if (EnPassantTarget.GetRank() != expectedRank)
        {
            return false;
        }

        var occupied = _pieces.Occupied;
        var pushedTo = SideToMove == PlayerColor.White ? EnPassantTarget - 8 : EnPassantTarget + 8;
        var pushedFrom = SideToMove == PlayerColor.White ? EnPassantTarget + 8 : EnPassantTarget - 8;
        var movedPawns = _pieces[SideToMove.Opponent(), PieceKind.Pawn];
        return !occupied.Intersects(EnPassantTarget)
            && movedPawns.Intersects(pushedTo)
            && !occupied.Intersects(pushedFrom);
    }
}
