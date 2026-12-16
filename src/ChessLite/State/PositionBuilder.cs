using System.Diagnostics.CodeAnalysis;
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
    private PositionSetup _setup;

    internal PositionBuilder(in PositionSetup setup)
    {
        _setup = setup;
    }

    internal ref PieceBitboards Pieces => ref _setup.Pieces;

    /// <summary>Gets the white pawn bitboard.</summary>
    public Bitboard WhitePawns => _setup.Pieces[PieceType.WhitePawn];

    /// <summary>Gets the white knight bitboard.</summary>
    public Bitboard WhiteKnights => _setup.Pieces[PieceType.WhiteKnight];

    /// <summary>Gets the white bishop bitboard.</summary>
    public Bitboard WhiteBishops => _setup.Pieces[PieceType.WhiteBishop];

    /// <summary>Gets the white rook bitboard.</summary>
    public Bitboard WhiteRooks => _setup.Pieces[PieceType.WhiteRook];

    /// <summary>Gets the white queen bitboard.</summary>
    public Bitboard WhiteQueens => _setup.Pieces[PieceType.WhiteQueen];

    /// <summary>Gets the white king bitboard.</summary>
    public Bitboard WhiteKing => _setup.Pieces[PieceType.WhiteKing];

    /// <summary>Gets the black pawn bitboard.</summary>
    public Bitboard BlackPawns => _setup.Pieces[PieceType.BlackPawn];

    /// <summary>Gets the black knight bitboard.</summary>
    public Bitboard BlackKnights => _setup.Pieces[PieceType.BlackKnight];

    /// <summary>Gets the black bishop bitboard.</summary>
    public Bitboard BlackBishops => _setup.Pieces[PieceType.BlackBishop];

    /// <summary>Gets the black rook bitboard.</summary>
    public Bitboard BlackRooks => _setup.Pieces[PieceType.BlackRook];

    /// <summary>Gets the black queen bitboard.</summary>
    public Bitboard BlackQueens => _setup.Pieces[PieceType.BlackQueen];

    /// <summary>Gets the black king bitboard.</summary>
    public Bitboard BlackKing => _setup.Pieces[PieceType.BlackKing];

    /// <summary>Gets the side whose turn it is to move. Defaults to <see cref="PlayerColor.White"/>.</summary>
    public PlayerColor SideToMove => _setup.SideToMove;

    /// <summary>Gets the castling rights.</summary>
    /// <remarks>
    /// A right is valid when the king of its color stands on its own back rank and the right's rook square holds
    /// a rook of that color on the same rank, on the h-file side of the king for a kingside right and on the a-file side
    /// for a queenside right. The king and the rooks need not stand on their standard squares, so a Chess960 position
    /// is set up by placing them and pointing the rook squares at the castling rooks with <see cref="SetCastlingRook"/>.
    /// </remarks>
    public CastlingRights CastlingRights => _setup.CastlingRights;

    /// <summary>
    /// Gets the square of the rook White castles kingside with. Defaults to <see cref="Square.h1"/>.
    /// Used only while <see cref="CastlingRights"/> contains <see cref="Primitives.CastlingRights.WhiteKingside"/>.
    /// </summary>
    public Square WhiteKingsideRook => _setup.WhiteKingsideRook;

    /// <summary>
    /// Gets the square of the rook White castles queenside with. Defaults to <see cref="Square.a1"/>.
    /// Used only while <see cref="CastlingRights"/> contains <see cref="Primitives.CastlingRights.WhiteQueenside"/>.
    /// </summary>
    public Square WhiteQueensideRook => _setup.WhiteQueensideRook;

    /// <summary>
    /// Gets the square of the rook Black castles kingside with. Defaults to <see cref="Square.h8"/>.
    /// Used only while <see cref="CastlingRights"/> contains <see cref="Primitives.CastlingRights.BlackKingside"/>.
    /// </summary>
    public Square BlackKingsideRook => _setup.BlackKingsideRook;

    /// <summary>
    /// Gets the square of the rook Black castles queenside with. Defaults to <see cref="Square.a8"/>.
    /// Used only while <see cref="CastlingRights"/> contains <see cref="Primitives.CastlingRights.BlackQueenside"/>.
    /// </summary>
    public Square BlackQueensideRook => _setup.BlackQueensideRook;

    /// <summary>
    /// Gets the raw FEN en passant target square, or <see cref="Square.None"/> when there is none.
    /// An adjacent pawn capable of capturing is not required.
    /// </summary>
    public Square EnPassantTarget => _setup.EnPassantTarget;

    /// <summary>Gets the number of halfmoves since the last pawn move or capture.</summary>
    public int HalfmoveClock => _setup.HalfmoveClock;

    /// <summary>Gets the fullmove number.</summary>
    public int FullmoveNumber => _setup.FullmoveNumber;

    /// <summary>Creates a builder for an empty board.</summary>
    /// <returns>A builder for an empty board with White to move.</returns>
    public static PositionBuilder CreateEmpty() => new(new PositionSetup());

    /// <summary>Creates a builder for the standard starting position.</summary>
    /// <returns>A builder for the standard starting position.</returns>
    public static PositionBuilder CreateInitial() => new(PositionSetup.CreateInitial());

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

        return _setup.Pieces.PieceAt(square);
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

        _setup.Pieces.ClearSquare(square);
        if (pieceType != PieceType.None)
        {
            _setup.Pieces[pieceType] |= Bitboard.Mask(square);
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

        _setup.Pieces.ClearSquare(square);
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

        _setup.Pieces[pieceType] = squares;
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

        _setup.SideToMove = sideToMove;
        return this;
    }

    /// <summary>Replaces the castling rights.</summary>
    /// <param name="castlingRights">The castling rights. <see cref="CastlingRights"/> describes when a right is valid.</param>
    /// <returns>This builder.</returns>
    public PositionBuilder SetCastlingRights(CastlingRights castlingRights)
    {
        _setup.CastlingRights = castlingRights;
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
        _setup.SetCastlingRook(right, rook);
        return this;
    }

    /// <summary>Sets the raw FEN en passant target square.</summary>
    /// <param name="enPassantTarget">The square a pawn skipped with a double push, or <see cref="Square.None"/>.</param>
    /// <returns>This builder.</returns>
    public PositionBuilder SetEnPassantTarget(Square enPassantTarget)
    {
        _setup.EnPassantTarget = enPassantTarget;
        return this;
    }

    /// <summary>Sets the number of halfmoves since the last pawn move or capture.</summary>
    /// <param name="halfmoveClock">The halfmove clock.</param>
    /// <returns>This builder.</returns>
    public PositionBuilder SetHalfmoveClock(int halfmoveClock)
    {
        _setup.HalfmoveClock = halfmoveClock;
        return this;
    }

    /// <summary>Sets the fullmove number.</summary>
    /// <param name="fullmoveNumber">The fullmove number.</param>
    /// <returns>This builder.</returns>
    public PositionBuilder SetFullmoveNumber(int fullmoveNumber)
    {
        _setup.FullmoveNumber = fullmoveNumber;
        return this;
    }

    /// <summary>Validates the builder's source-data invariants without constructing a position.</summary>
    /// <returns>All source-data errors found in the builder.</returns>
    public PositionValidationError Validate() => _setup.Validate();

    /// <summary>Builds a playable position after validating this builder and its legal-move capacity.</summary>
    /// <returns>A new playable position.</returns>
    /// <exception cref="PositionValidationException">Thrown when the builder is structurally invalid.</exception>
    public Position Build() => _setup.Build();

    /// <summary>Attempts to validate and build a playable position within the supported legal-move capacity.</summary>
    /// <param name="position">The new position when validation succeeds; otherwise, <see langword="null"/>.</param>
    /// <param name="errors">All structural errors found in the builder.</param>
    /// <returns><see langword="true"/> when the position was built; otherwise, <see langword="false"/>.</returns>
    public bool TryBuild(
        [NotNullWhen(true)] out Position? position,
        out PositionValidationError errors) => _setup.TryBuild(out position, out errors);

    internal Position BuildUnchecked() => _setup.BuildUnchecked();
}
