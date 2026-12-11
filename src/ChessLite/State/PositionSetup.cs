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
    private PieceBitboards _pieces;

    private PositionSetup()
    {
    }

    internal PieceBitboards Pieces
    {
        get => _pieces;
        set => _pieces = value;
    }

    /// <summary>Gets or sets the white pawn bitboard.</summary>
    public Bitboard WhitePawns
    {
        get => _pieces[PieceType.WhitePawn];
        set => _pieces[PieceType.WhitePawn] = value;
    }

    /// <summary>Gets or sets the white knight bitboard.</summary>
    public Bitboard WhiteKnights
    {
        get => _pieces[PieceType.WhiteKnight];
        set => _pieces[PieceType.WhiteKnight] = value;
    }

    /// <summary>Gets or sets the white bishop bitboard.</summary>
    public Bitboard WhiteBishops
    {
        get => _pieces[PieceType.WhiteBishop];
        set => _pieces[PieceType.WhiteBishop] = value;
    }

    /// <summary>Gets or sets the white rook bitboard.</summary>
    public Bitboard WhiteRooks
    {
        get => _pieces[PieceType.WhiteRook];
        set => _pieces[PieceType.WhiteRook] = value;
    }

    /// <summary>Gets or sets the white queen bitboard.</summary>
    public Bitboard WhiteQueens
    {
        get => _pieces[PieceType.WhiteQueen];
        set => _pieces[PieceType.WhiteQueen] = value;
    }

    /// <summary>Gets or sets the white king bitboard.</summary>
    public Bitboard WhiteKing
    {
        get => _pieces[PieceType.WhiteKing];
        set => _pieces[PieceType.WhiteKing] = value;
    }

    /// <summary>Gets or sets the black pawn bitboard.</summary>
    public Bitboard BlackPawns
    {
        get => _pieces[PieceType.BlackPawn];
        set => _pieces[PieceType.BlackPawn] = value;
    }

    /// <summary>Gets or sets the black knight bitboard.</summary>
    public Bitboard BlackKnights
    {
        get => _pieces[PieceType.BlackKnight];
        set => _pieces[PieceType.BlackKnight] = value;
    }

    /// <summary>Gets or sets the black bishop bitboard.</summary>
    public Bitboard BlackBishops
    {
        get => _pieces[PieceType.BlackBishop];
        set => _pieces[PieceType.BlackBishop] = value;
    }

    /// <summary>Gets or sets the black rook bitboard.</summary>
    public Bitboard BlackRooks
    {
        get => _pieces[PieceType.BlackRook];
        set => _pieces[PieceType.BlackRook] = value;
    }

    /// <summary>Gets or sets the black queen bitboard.</summary>
    public Bitboard BlackQueens
    {
        get => _pieces[PieceType.BlackQueen];
        set => _pieces[PieceType.BlackQueen] = value;
    }

    /// <summary>Gets or sets the black king bitboard.</summary>
    public Bitboard BlackKing
    {
        get => _pieces[PieceType.BlackKing];
        set => _pieces[PieceType.BlackKing] = value;
    }

    /// <summary>Gets or sets a value indicating whether it is White's turn to move.</summary>
    public bool WhiteToMove
    {
        get => SideToMove == PlayerColor.White;
        set => SideToMove = PlayerColor.FromIsWhite(value);
    }

    /// <summary>Gets or sets the side whose turn it is to move. Defaults to <see cref="PlayerColor.White"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is neither White nor Black.</exception>
    public PlayerColor SideToMove
    {
        get;
        set
        {
            if (value is not (PlayerColor.White or PlayerColor.Black))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            field = value;
        }
    }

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
        ReadOnlySpan<PieceKind> backRank =
        [
            PieceKind.Rook, PieceKind.Knight, PieceKind.Bishop, PieceKind.Queen,
            PieceKind.King, PieceKind.Bishop, PieceKind.Knight, PieceKind.Rook,
        ];
        var setup = new PositionSetup { CastlingRights = CastlingLayout.AllRights };
        for (var file = 0; file < backRank.Length; file++)
        {
            setup._pieces[PieceType.Of(PlayerColor.White, backRank[file])] |= Bitboard.Mask(SquareExtensions.FromRankFile(0, file));
            setup._pieces[PieceType.Of(PlayerColor.Black, backRank[file])] |= Bitboard.Mask(SquareExtensions.FromRankFile(7, file));
        }

        setup._pieces[PieceType.WhitePawn] = Constants.Rank2;
        setup._pieces[PieceType.BlackPawn] = Constants.Rank7;
        return setup;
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

        _pieces.ClearSquare(square);
        if (pieceType != PieceType.None)
        {
            _pieces[pieceType] |= Bitboard.Mask(square);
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

        _pieces.ClearSquare(square);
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

        if (_pieces.HasOverlap) errors |= PositionValidationError.OverlappingPieces;
        if (!HasValidPieceCounts()) errors |= PositionValidationError.InvalidPieceCounts;
        if (((WhitePawns | BlackPawns) & (Constants.Rank1 | Constants.Rank8)).IsNotEmpty()) errors |= PositionValidationError.PawnsOnBackRank;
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
