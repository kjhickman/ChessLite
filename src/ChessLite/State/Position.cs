using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using ChessLite.Parsing;

namespace ChessLite;

/// <summary>
/// Represents a chess position, including piece placement, side to move, castling rights, and other state.
/// </summary>
/// <remarks>
/// Position state is externally read-only so its derived occupancy, mailbox, and hash data remain consistent.
/// Use <see cref="PositionBuilder"/> to edit position source data and build a new playable position.
/// Two positions are equal when <see cref="Fen.Format(Position)"/> writes the same text for both.
/// </remarks>
public sealed class Position : IEquatable<Position>
{
    #region Fields and Properties

    private const string PieceLetters = ".PNBRQKpnbrqk";

    private PieceBitboards _pieces;

    /// <summary>Gets the bitboard representing the positions of all white pawns.</summary>
    public Bitboard WhitePawns
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _pieces[PieceType.WhitePawn];
    }

    /// <summary>Gets the bitboard representing the positions of all white knights.</summary>
    public Bitboard WhiteKnights
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _pieces[PieceType.WhiteKnight];
    }

    /// <summary>Gets the bitboard representing the positions of all white bishops.</summary>
    public Bitboard WhiteBishops
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _pieces[PieceType.WhiteBishop];
    }

    /// <summary>Gets the bitboard representing the positions of all white rooks.</summary>
    public Bitboard WhiteRooks
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _pieces[PieceType.WhiteRook];
    }

    /// <summary>Gets the bitboard representing the positions of all white queens.</summary>
    public Bitboard WhiteQueens
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _pieces[PieceType.WhiteQueen];
    }

    /// <summary>Gets the bitboard representing the position of the white king.</summary>
    public Bitboard WhiteKing
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _pieces[PieceType.WhiteKing];
    }

    /// <summary>Gets the bitboard representing the positions of all black pawns.</summary>
    public Bitboard BlackPawns
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _pieces[PieceType.BlackPawn];
    }

    /// <summary>Gets the bitboard representing the positions of all black knights.</summary>
    public Bitboard BlackKnights
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _pieces[PieceType.BlackKnight];
    }

    /// <summary>Gets the bitboard representing the positions of all black bishops.</summary>
    public Bitboard BlackBishops
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _pieces[PieceType.BlackBishop];
    }

    /// <summary>Gets the bitboard representing the positions of all black rooks.</summary>
    public Bitboard BlackRooks
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _pieces[PieceType.BlackRook];
    }

    /// <summary>Gets the bitboard representing the positions of all black queens.</summary>
    public Bitboard BlackQueens
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _pieces[PieceType.BlackQueen];
    }

    /// <summary>Gets the bitboard representing the position of the black king.</summary>
    public Bitboard BlackKing
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _pieces[PieceType.BlackKing];
    }

    private PlayerColor _sideToMove;

    /// <summary>Gets the side whose turn it is to move.</summary>
    public PlayerColor SideToMove
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _sideToMove;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal set => _sideToMove = value;
    }

    /// <summary>Gets the current castling rights for both sides.</summary>
    public CastlingRights CastlingRights { get; internal set; }

    internal CastlingLayout CastlingLayout { get; private set; } = CastlingLayout.Standard;

    /// <summary>
    /// Gets the square of the rook White castles kingside with,
    /// or <see cref="Square.None"/> when White has no kingside castling right.
    /// </summary>
    public Square WhiteKingsideRook => GetCastlingRook(CastlingRights.WhiteKingside);

    /// <summary>
    /// Gets the square of the rook White castles queenside with,
    /// or <see cref="Square.None"/> when White has no queenside castling right.
    /// </summary>
    public Square WhiteQueensideRook => GetCastlingRook(CastlingRights.WhiteQueenside);

    /// <summary>
    /// Gets the square of the rook Black castles kingside with,
    /// or <see cref="Square.None"/> when Black has no kingside castling right.
    /// </summary>
    public Square BlackKingsideRook => GetCastlingRook(CastlingRights.BlackKingside);

    /// <summary>
    /// Gets the square of the rook Black castles queenside with,
    /// or <see cref="Square.None"/> when Black has no queenside castling right.
    /// </summary>
    public Square BlackQueensideRook => GetCastlingRook(CastlingRights.BlackQueenside);

    /// <summary>
    /// Gets a value indicating whether a castling right this position holds castles from Chess960 squares, with the
    /// king of its side off <c>e1</c> or <c>e8</c> or its rook off its corner.
    /// </summary>
    /// <remarks>
    /// <para>
    /// When <see langword="true"/>, a castle written in standard form can read back as a different move or not at all,
    /// while the Chess960 form always reads back as the castle. Pass it as the <c>chess960</c> argument of
    /// <see cref="Uci.Format(Move, bool)"/> and
    /// <see cref="TryParseUciMove(ReadOnlySpan{char}, bool, out Move)"/>, or as <c>UCI_Chess960</c> to an engine.
    /// <see cref="Pgn.FromGame"/> adds a <c>Variant "Chess960"</c> header by the same rule on the game's initial
    /// position.
    /// </para>
    /// <para>
    /// Reads only the rights the position holds now. A side without rights counts as standard wherever its king
    /// stands, Chess960 arrangement 518 is <see langword="false"/>, and a Chess960 game becomes
    /// <see langword="false"/> once every right off the standard squares has been lost. Two positions that are
    /// <see cref="Equals(Position)"/> always agree, and <see cref="Fen"/> round trips keep the answer.
    /// </para>
    /// <para>Does not allocate.</para>
    /// </remarks>
    public bool HasChess960CastlingRights => CastlingRights.ContainsAny(CastlingLayout.Chess960Rights);

    private Square GetCastlingRook(CastlingRights right) =>
        CastlingRights.ContainsAny(right) ? CastlingLayout.GetRookSquare(right) : Square.None;

    private Square GetBuilderCastlingRook(CastlingRights right) =>
        (CastlingRights.ContainsAny(right) ? CastlingLayout : CastlingLayout.Standard).GetRookSquare(right);

    private const int LegalEnPassantFlag = 64;
    private int _enPassantState = (int)Square.None;

    /// <summary>
    /// Gets the raw FEN en passant target square, or <see cref="Square.None"/> if no target was recorded.
    /// The target can be present even when no legal en passant capture is available.
    /// </summary>
    public Square EnPassantTarget => _enPassantState < 0 ? Square.None : (Square)(_enPassantState & 63);

    /// <summary>Gets the legal en passant target square, or <see cref="Square.None"/> if no legal en passant capture is possible.</summary>
    public Square LegalEnPassantTarget => HasLegalEnPassant ? (Square)(_enPassantState & 63) : Square.None;

    /// <summary>Gets a value indicating whether a legal en passant capture is available for the current side to move.</summary>
    public bool HasLegalEnPassant => _enPassantState >= LegalEnPassantFlag;

    internal int EnPassantState => _enPassantState;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void SetEnPassantState(Square target, bool hasLegalEnPassant)
    {
        _enPassantState = target == Square.None
            ? (int)Square.None
            : (int)target | (hasLegalEnPassant ? LegalEnPassantFlag : 0);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void SetEnPassantState(int state)
    {
        _enPassantState = state;
    }

    /// <summary>Gets the halfmove clock, used for the fifty-move rule.</summary>
    public int HalfmoveClock { get; internal set; }

    /// <summary>Gets the fullmove number, starting at 1 and incrementing after Black's move.</summary>
    public int FullmoveNumber { get; internal set; }

    /// <summary>Gets the Zobrist hash of the current position, used for transposition tables and repetition detection.</summary>
    public ulong ZobristHash { get; internal set; }

    /// <summary>
    /// Gets the Zobrist hash of the pawns of both colors, ignoring every other piece and all other position state.
    /// </summary>
    public ulong PawnKey { get; internal set; }

    #endregion

    #region Derived Bitboards

    private ColorBitboards _occupancy;

    /// <summary>Gets a bitboard representing all white pieces.</summary>
    public Bitboard WhitePieces
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _occupancy[PlayerColor.White];
    }

    /// <summary>Gets a bitboard representing all black pieces.</summary>
    public Bitboard BlackPieces
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _occupancy[PlayerColor.Black];
    }

    /// <summary>Gets a bitboard representing all occupied squares.</summary>
    public Bitboard AllPieces { get; private set; }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Bitboard Occupancy(PlayerColor color) => color == PlayerColor.White ? WhitePieces : BlackPieces;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void ToggleOccupancy(PlayerColor mover, Bitboard own, Bitboard enemy)
    {
        _occupancy[mover] ^= own;
        _occupancy[mover.Opponent()] ^= enemy;
        AllPieces ^= own ^ enemy;
    }

    [InlineArray(Length)]
    private struct ColorBitboards
    {
        private const int Length = 2;

        private Bitboard _first;

        [UnscopedRef]
        internal ref Bitboard this[PlayerColor color]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => ref Unsafe.Add(ref _first, (int)color & (Length - 1));
        }
    }

    #endregion

    #region Mailbox

    private Mailbox _mailbox;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal PieceType PieceOn(Square square) => _mailbox[square];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void SetPieceOn(Square square, PieceType pieceType) => _mailbox[square] = pieceType;

    [InlineArray(Length)]
    private struct Mailbox
    {
        private const int Length = 64;

        private PieceType _first;

        [UnscopedRef]
        internal ref PieceType this[Square square]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => ref Unsafe.Add(ref _first, (int)square & (Length - 1));
        }
    }

    #endregion

    /// <summary>
    /// Default constructor: sets up the standard starting position.
    /// </summary>
    public Position()
        : this(initializeStartingPosition: true)
    {
    }

    internal Position(bool initializeStartingPosition)
    {
        if (!initializeStartingPosition)
        {
            return;
        }

        var initial = PositionSetup.CreateInitial();
        Initialize(in initial);
    }

    /// <summary>
    /// Returns a human-readable string representation of the board.
    /// </summary>
    /// <returns>A string displaying the board with file and rank labels.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine("  a b c d e f g h");
        sb.AppendLine("  ----------------");
        for (var rank = 7; rank >= 0; rank--)
        {
            sb.Append($"{rank + 1}| ");
            for (var file = 0; file < 8; file++)
            {
                sb.Append(PieceLetters[(int)PieceOn((Square)(rank * 8 + file))]);
                sb.Append(' ');
            }
            sb.AppendLine("|");
        }
        sb.AppendLine("  ----------------");
        return sb.ToString();
    }

    /// <summary>Determines whether this position equals another position.</summary>
    /// <param name="other">The position to compare with this position.</param>
    /// <returns>
    /// <see langword="true"/> if <see cref="Fen.Format(Position)"/> would write the same text for both positions.
    /// Otherwise, <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// Compares piece placement, side to move, castling rights with their rook squares, the raw en passant target,
    /// the halfmove clock and the fullmove number. Does not allocate.
    /// Equality is stricter than repetition. Positions that repeat can differ in their clocks or in an en passant
    /// target that no pawn can capture. Compare <see cref="ZobristHash"/> to detect repetitions.
    /// </remarks>
    public bool Equals(Position? other) =>
        ReferenceEquals(this, other)
        || (other is not null
            && _pieces.HasSamePlacement(in other._pieces)
            && _sideToMove == other._sideToMove
            && WhiteKingsideRook == other.WhiteKingsideRook
            && WhiteQueensideRook == other.WhiteQueensideRook
            && BlackKingsideRook == other.BlackKingsideRook
            && BlackQueensideRook == other.BlackQueensideRook
            && EnPassantTarget == other.EnPassantTarget
            && HalfmoveClock == other.HalfmoveClock
            && FullmoveNumber == other.FullmoveNumber);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is Position other && Equals(other);

    /// <summary>Gets a hash code derived from <see cref="ZobristHash"/>.</summary>
    /// <returns>A hash code that is the same for equal positions.</returns>
    /// <remarks>
    /// Only a <see cref="Game"/> changes a position, and only its own <see cref="Game.Position"/>.
    /// A move gives that position a new hash code, so store a <see cref="Clone"/> of <see cref="Game.Position"/>
    /// as a dictionary key or set member.
    /// </remarks>
    public override int GetHashCode() => ZobristHash.GetHashCode();

    /// <summary>Determines whether two positions are equal by value.</summary>
    /// <param name="left">The first position to compare.</param>
    /// <param name="right">The second position to compare.</param>
    /// <returns>
    /// <see langword="true"/> if both are <see langword="null"/> or <see cref="Equals(Position)"/> holds.
    /// Otherwise, <see langword="false"/>.
    /// </returns>
    /// <remarks>Compares values, not references. Use <see cref="object.ReferenceEquals(object, object)"/> for identity.</remarks>
    public static bool operator ==(Position? left, Position? right) => left is null ? right is null : left.Equals(right);

    /// <summary>Determines whether two positions differ by value.</summary>
    /// <param name="left">The first position to compare.</param>
    /// <param name="right">The second position to compare.</param>
    /// <returns><see langword="true"/> if the positions are not equal. Otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(Position? left, Position? right) => !(left == right);

    /// <summary>
    /// Gets the bitboard for the specified piece type.
    /// </summary>
    /// <param name="pieceType">The piece type to get the bitboard for.</param>
    /// <returns>The bitboard containing pieces of the specified type.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <paramref name="pieceType"/> is <see cref="PieceType.None"/>.</exception>
    public Bitboard GetPieceBitboard(PieceType pieceType)
    {
        if (pieceType is < PieceType.WhitePawn or > PieceType.BlackKing)
        {
            throw new InvalidOperationException("No matching piece found for given piece type.");
        }

        return _pieces[pieceType];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ref Bitboard GetMutablePieceBitboard(PieceType pieceType) => ref _pieces[pieceType];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Bitboard Pieces(PlayerColor color, PieceKind kind) => color == PlayerColor.White
        ? _pieces[PieceType.Of(PlayerColor.White, kind)]
        : _pieces[PieceType.Of(PlayerColor.Black, kind)];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Bitboard DiagonalSliders(PlayerColor color) => Pieces(color, PieceKind.Bishop) | Pieces(color, PieceKind.Queen);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Bitboard OrthogonalSliders(PlayerColor color) => Pieces(color, PieceKind.Rook) | Pieces(color, PieceKind.Queen);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Square KingSquare(PlayerColor color) => Pieces(color, PieceKind.King).GetFirstSquare();

    /// <summary>
    /// Gets the piece occupying the specified square, or <see cref="PieceType.None"/> if the square is empty.
    /// </summary>
    /// <param name="square">The square to inspect.</param>
    /// <returns>The piece occupying <paramref name="square"/>, or <see cref="PieceType.None"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="square"/> is not a valid board square.</exception>
    public PieceType PieceAt(Square square)
    {
        if (!square.IsValid())
        {
            throw new ArgumentOutOfRangeException(nameof(square));
        }

        return PieceOn(square);
    }

    /// <summary>Gets the squares attacked by the specified side in the current position.</summary>
    /// <param name="side">The side whose attacks are returned.</param>
    /// <returns>The union of the side's attacked squares.</returns>
    /// <remarks>Includes attacks by pinned pieces and attacks on friendly pieces. Does not check move legality.</remarks>
    public Bitboard GetAttacks(PlayerColor side) => AttackGeneration.CalculateAttacks(this, side);

    /// <summary>Determines whether the specified side attacks a square in the current position.</summary>
    /// <param name="square">The square to test.</param>
    /// <param name="attacker">The side whose attacks are tested.</param>
    /// <returns><see langword="true"/> if the side attacks the square. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>Includes attacks by pinned pieces and attacks on friendly pieces. Does not check move legality.</remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="square"/> is not a valid board square.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsSquareAttacked(Square square, PlayerColor attacker)
    {
        Attacks.ValidateSquare(square);
        return AttackGeneration.IsSquareAttacked(this, square, attacker);
    }

    /// <summary>Gets the pieces of both colors that attack a square under the supplied occupancy.</summary>
    /// <param name="square">The square to test.</param>
    /// <param name="occupancy">The squares that contain active pieces or block sliding attacks.</param>
    /// <returns>A bitboard of the squares occupied by the attackers, including pinned pieces.</returns>
    /// <remarks>
    /// Pass <see cref="AllPieces"/> to query the current position. A piece whose bit is clear in
    /// <paramref name="occupancy"/> neither blocks attacks nor appears in the result. Setting a bit
    /// on an empty square blocks sliding attacks without adding an attacker. Zero occupancy returns
    /// an empty bitboard. Intersect the result with <see cref="WhitePieces"/> or <see cref="BlackPieces"/>
    /// to filter by color.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="square"/> is not a valid board square.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Bitboard GetAttackersTo(Square square, Bitboard occupancy)
    {
        Attacks.ValidateSquare(square);
        return AttackGeneration.GetAttackersTo(this, square, occupancy);
    }

    /// <summary>Gets the pieces of the side to move that are absolutely pinned to their own king.</summary>
    /// <returns>A bitboard of the squares occupied by the pinned pieces, empty when no piece is pinned.</returns>
    /// <remarks>
    /// A piece is pinned when it is the only piece between its king and an enemy bishop, rook or queen that would attack
    /// the king along their shared diagonal or line. Two pieces between them, of either color, pin neither. A pinned
    /// piece may still move along that line. A pawn that may not capture en passant only because the capture would
    /// remove two pieces from a rank is not counted. Computed on each call, and does not allocate.
    /// </remarks>
    public Bitboard GetPinnedPieces() => MoveGeneration.GetPinnedPieces(this);

    /// <summary>Determines whether the opposing king would be in check after a move without changing this position.</summary>
    /// <param name="move">A trusted legal move for the current side to move.</param>
    /// <returns><see langword="true"/> if the moving side would attack the opposing king after the move. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Does not validate move legality. On a structurally valid setup, a check that already exists counts if it persists after the move.
    /// </remarks>
    /// <exception cref="ArgumentException"><paramref name="move"/> is <see cref="Move.NullMove"/>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool GivesCheck(Move move)
    {
        if (move == Move.NullMove)
        {
            ThrowNullMove(nameof(move));
        }

        return AttackGeneration.GivesCheck(this, move);
    }

    /// <summary>Determines whether the side to move has at least one legal move in the current position.</summary>
    /// <returns><see langword="true"/> if a legal move exists. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Stops at the first legal move found and does not allocate. Returns the same result as counting every legal move.
    /// </remarks>
    public bool HasAnyLegalMove() => MoveGeneration.HasLegalMove(this);

    /// <summary>Writes the legal tactical moves of the side to move to the specified span.</summary>
    /// <param name="moves">
    /// The span to write the legal tactical moves to. It needs room for every move written, and
    /// <see cref="Move.MaxLegalMoves"/> moves always suffice.
    /// </param>
    /// <returns>The number of legal tactical moves written to the span.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="moves"/> has no room for every move written.</exception>
    /// <remarks>
    /// Includes captures, en passant, and every promotion, whether or not it captures.
    /// Omits quiet moves, double pawn pushes and castling. Together with <see cref="WriteLegalQuietMoves(Span{Move})"/>,
    /// covers every legal move exactly once.
    /// </remarks>
    public int WriteLegalTacticalMoves(Span<Move> moves) => MoveGeneration.Generate(this, moves, MoveSelection.Tactical);

    /// <summary>Writes the legal quiet moves of the side to move to the specified span.</summary>
    /// <param name="moves">
    /// The span to write the legal quiet moves to. It needs room for every move written, and
    /// <see cref="Move.MaxLegalMoves"/> moves always suffice.
    /// </param>
    /// <returns>The number of legal quiet moves written to the span.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="moves"/> has no room for every move written.</exception>
    /// <remarks>
    /// Includes non-capturing moves that are not promotions, such as pawn pushes, double pawn pushes, piece moves and castling.
    /// Omits captures, en passant and every promotion. Together with <see cref="WriteLegalTacticalMoves(Span{Move})"/>,
    /// covers every legal move exactly once.
    /// </remarks>
    public int WriteLegalQuietMoves(Span<Move> moves) => MoveGeneration.Generate(this, moves, MoveSelection.Quiets);

    /// <summary>Writes all legal moves of the side to move to the specified span.</summary>
    /// <param name="moves">
    /// The span to write the legal moves to. It needs room for every move written, and
    /// <see cref="Move.MaxLegalMoves"/> moves always suffice.
    /// </param>
    /// <returns>The number of legal moves written to the span.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="moves"/> has no room for every move written.</exception>
    public int WriteLegalMoves(Span<Move> moves) => MoveGeneration.GenerateLegalMoves(this, moves);

    /// <summary>Writes the legal captures of the side to move to the specified span.</summary>
    /// <param name="moves">
    /// The span to write the legal captures to. It needs room for every move written, and
    /// <see cref="Move.MaxLegalMoves"/> moves always suffice.
    /// </param>
    /// <returns>The number of legal captures written to the span.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="moves"/> has no room for every move written.</exception>
    /// <remarks>
    /// Includes en passant and capturing promotions. Omits quiet moves, castling and non-capturing promotions.
    /// Intended for quiescence search.
    /// </remarks>
    public int WriteLegalCaptures(Span<Move> moves) => MoveGeneration.Generate(this, moves, MoveSelection.Captures);

    /// <summary>Writes the legal moves that start on the specified square to the specified span.</summary>
    /// <param name="from">The source square to filter by.</param>
    /// <param name="moves">
    /// The span to write the matching legal moves to. It needs room for every move written, and
    /// <see cref="Move.MaxLegalMoves"/> moves always suffice.
    /// </param>
    /// <returns>The number of matching legal moves written to the span.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="moves"/> has no room for every move written.</exception>
    public int WriteLegalMovesFrom(Square from, Span<Move> moves)
    {
        Span<Move> legalMoves = stackalloc Move[Move.MaxLegalMoves];
        var count = MoveGeneration.GenerateLegalMoves(this, legalMoves);
        var written = 0;

        for (var i = 0; i < count; i++)
        {
            var move = legalMoves[i];
            if (move.From == from)
            {
                if (written == moves.Length)
                {
                    throw MoveGeneration.CreateSpanTooShortException();
                }

                moves[written++] = move;
            }
        }

        return written;
    }

    /// <summary>Gets the legal moves of the side to move as a new array.</summary>
    /// <returns>An array that holds exactly the legal moves.</returns>
    /// <remarks>Use <see cref="WriteLegalMoves(Span{Move})"/> to avoid the allocation.</remarks>
    public Move[] GetLegalMoves()
    {
        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        return moves[..MoveGeneration.GenerateLegalMoves(this, moves)].ToArray();
    }

    /// <summary>Gets the legal move matching the specified source, destination, and promotion piece.</summary>
    /// <param name="from">The source square.</param>
    /// <param name="to">The destination square.</param>
    /// <param name="promotion">The promotion piece, or <see cref="PromotedPieceType.None"/> for non-promotion moves.</param>
    /// <param name="move">The matching legal move, or <see cref="Move.NullMove"/> if no match was found.</param>
    /// <returns><see langword="true"/> if a matching legal move was found. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Validates only the specified candidate and does not generate the other legal moves.
    /// Returns <see langword="false"/> for squares that are not on the board instead of throwing.
    /// A king move of two or more files to its castling square matches the castle, even when that square holds the castling rook.
    /// A Chess960 castle that moves its king one file, or not at all, has no squares of its own:
    /// a king step with the same squares matches the king step, and the castle never matches.
    /// <see cref="TryParseUciMove(ReadOnlySpan{char}, bool, out Move)"/> matches it by its rook's square,
    /// and <see cref="Game.TryMakeMove(Move)"/> by its castle type.
    /// </remarks>
    public bool TryGetLegalMove(Square from, Square to, PromotedPieceType promotion, out Move move) =>
        MoveGeneration.TryGetLegalMove(this, from, to, promotion, out move);

    /// <summary>
    /// Parses a move in strict lowercase UCI notation and gets the matching legal move for this position.
    /// </summary>
    /// <param name="uciMove">The UCI move text, for example <c>e2e4</c> or <c>e7e8q</c>.</param>
    /// <param name="move">
    /// The matching legal move, equal to the one produced by <see cref="WriteLegalMoves(Span{Move})"/>,
    /// or <see cref="Move.NullMove"/> if <paramref name="uciMove"/> is malformed or not legal in this position.
    /// </param>
    /// <returns><see langword="true"/> if a matching legal move was found. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Does not allocate and does not throw.
    /// A castle is written as its king's square followed by the king's destination, for example <c>e1g1</c>, and matches
    /// as <see cref="TryGetLegalMove(Square, Square, PromotedPieceType, out Move)"/> describes.
    /// </remarks>
    public bool TryParseUciMove(ReadOnlySpan<char> uciMove, out Move move) => TryParseUciMove(uciMove, chess960: false, out move);

    /// <summary>
    /// Parses a move in strict lowercase UCI notation, in standard or Chess960 form, and gets the matching legal move
    /// for this position.
    /// </summary>
    /// <param name="uciMove">The UCI move text, for example <c>e2e4</c>, <c>e7e8q</c>, or the Chess960 castle <c>b1a1</c>.</param>
    /// <param name="chess960">
    /// <see langword="true"/> to read castles as engines do when the <c>UCI_Chess960</c> option is on.
    /// A king move onto the square of a rook it holds a castling right with names that castle, for example <c>e1h1</c>
    /// for an orthodox kingside castle or <c>b1a1</c> for a king on b1 castling with the rook on a1.
    /// Every other king move names a king step, so a castle written as the king's square followed by its destination,
    /// for example <c>e1g1</c> with the rook on h1, is not legal.
    /// <see langword="false"/> to read moves as <see cref="TryParseUciMove(ReadOnlySpan{char}, out Move)"/> does.
    /// </param>
    /// <param name="move">
    /// The matching legal move, equal to the one produced by <see cref="WriteLegalMoves(Span{Move})"/>,
    /// or <see cref="Move.NullMove"/> if <paramref name="uciMove"/> is malformed or not legal in this position.
    /// </param>
    /// <returns><see langword="true"/> if a matching legal move was found. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Does not allocate and does not throw.
    /// Moves other than castles read the same in both forms. <see cref="Uci.Format(Move, bool)"/> writes each form.
    /// </remarks>
    public bool TryParseUciMove(ReadOnlySpan<char> uciMove, bool chess960, out Move move)
    {
        if (!UciParser.TryParse(uciMove, out var from, out var to, out var promotion))
        {
            move = Move.NullMove;
            return false;
        }

        return chess960
            ? MoveGeneration.TryGetLegalMoveWithRookCastle(this, from, to, promotion, out move)
            : TryGetLegalMove(from, to, promotion, out move);
    }

    /// <summary>
    /// Parses a move in Standard Algebraic Notation (SAN) and gets the matching legal move for this position.
    /// </summary>
    /// <param name="sanMove">The SAN move text, for example <c>Nf3</c>, <c>exd5</c>, <c>e8=Q</c>, or <c>O-O</c>.</param>
    /// <param name="move">
    /// The matching legal move, equal to the one produced by <see cref="WriteLegalMoves(Span{Move})"/>,
    /// or <see cref="Move.NullMove"/> if <paramref name="sanMove"/> is malformed, ambiguous, or not legal in this position.
    /// </param>
    /// <returns><see langword="true"/> if exactly one legal move matches. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// <para>Does not allocate and does not throw.</para>
    /// <para>
    /// A move is an optional uppercase piece letter (<c>N</c>, <c>B</c>, <c>R</c>, <c>Q</c>, or <c>K</c>), an optional
    /// origin file, rank, or square, <c>x</c> right before the destination square when the move captures, the destination
    /// square, and, for a promotion, the piece written as <c>=Q</c>, <c>=q</c>, or <c>Q</c>. A capture needs its
    /// <c>x</c>, and a move that captures nothing must not have one. A pawn capture gives its origin, usually its file
    /// as in <c>exd5</c>, and any other pawn move gives none. Castles are <c>O-O</c> and <c>O-O-O</c>, or
    /// <c>0-0</c> and <c>0-0-0</c>. Trailing <c>+</c>, <c>#</c>, <c>!</c>, and <c>?</c> are ignored, and nothing else
    /// may follow the move.
    /// </para>
    /// </remarks>
    public bool TryParseSanMove(ReadOnlySpan<char> sanMove, out Move move) => SanParser.TryMatch(this, sanMove, out move, out _);

    /// <summary>Determines whether the side to move is in check.</summary>
    /// <returns><see langword="true"/> if the side to move is in check. Otherwise, <see langword="false"/>.</returns>
    public bool IsInCheck()
    {
        var us = SideToMove;
        return AttackGeneration.IsSquareAttacked(this, KingSquare(us), us.Opponent());
    }

    /// <summary>Determines whether neither side has the material to checkmate by any series of legal moves.</summary>
    /// <returns><see langword="true"/> if neither side can checkmate. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Equal to <see cref="HasInsufficientMaterial(PlayerColor)"/> holding for both sides. Does not allocate.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool HasInsufficientMaterial() =>
        (WhitePawns | BlackPawns | WhiteRooks | BlackRooks | WhiteQueens | BlackQueens).IsEmpty() && MinorPiecesCannotMate();

    [MethodImpl(MethodImplOptions.NoInlining)]
    private bool MinorPiecesCannotMate()
    {
        var bishops = WhiteBishops | BlackBishops;
        var knights = WhiteKnights | BlackKnights;
        if (knights.IsNotEmpty())
        {
            return bishops.IsEmpty() && knights.Count() == 1;
        }

        return AreOnOneSquareColor(bishops);
    }

    /// <summary>Determines whether one side lacks the material to checkmate by any series of legal moves.</summary>
    /// <param name="side">The side whose mating material is judged.</param>
    /// <returns><see langword="true"/> if <paramref name="side"/> cannot checkmate. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// A lone king cannot checkmate. A king with one knight, or with bishops on one square color only, cannot checkmate a lone king.
    /// Bishops on one square color also cannot checkmate a king whose only other pieces are bishops on that same color.
    /// Any other material can checkmate. <see cref="HasInsufficientMaterial()"/> is the two-sided check. Does not allocate.
    /// </remarks>
    public bool HasInsufficientMaterial(PlayerColor side)
    {
        var attacker = PlayerColor.FromIsWhite(side == PlayerColor.White);
        var defender = attacker.Opponent();
        var army = Occupancy(attacker) & ~Pieces(attacker, PieceKind.King);
        var knights = Pieces(attacker, PieceKind.Knight);
        var bishops = Pieces(attacker, PieceKind.Bishop);
        var defenderArmy = Occupancy(defender) & ~Pieces(defender, PieceKind.King);
        var defenderBishops = Pieces(defender, PieceKind.Bishop);

        if (army.IsEmpty())
        {
            return true;
        }

        if (army == knights)
        {
            return knights.Count() == 1 && defenderArmy.IsEmpty();
        }

        if (army == bishops)
        {
            return defenderArmy == defenderBishops && AreOnOneSquareColor(bishops | defenderBishops);
        }

        return false;
    }

    /// <summary>Gets whether the side to move is in check, has a legal move, and whether mating material remains.</summary>
    /// <returns>The status of this position.</returns>
    public PositionStatus GetPositionStatus()
    {
        var hasLegalMoves = MoveGeneration.HasLegalMove(this, out var inCheck);
        return new PositionStatus(inCheck, hasLegalMoves, HasInsufficientMaterial());
    }

    private static bool AreOnOneSquareColor(Bitboard bishops) =>
        (bishops & Constants.DarkSquares).IsEmpty() || (bishops & ~Constants.DarkSquares).IsEmpty();

    [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNullMove(string paramName) => throw new ArgumentException("Move cannot be a null move.", paramName);

    private void RebuildDerivedBoards()
    {
        _occupancy = default;
        _mailbox = default;
        for (var piece = PieceType.WhitePawn; piece <= PieceType.BlackKing; piece++)
        {
            var squares = _pieces[piece];
            _occupancy[PlayerColor.FromIsWhite(piece.IsWhite())] |= squares;
            while (squares.IsNotEmpty())
            {
                SetPieceOn(squares.GetFirstSquare(), piece);
                squares &= squares - 1;
            }
        }

        AllPieces = WhitePieces | BlackPieces;
    }

    /// <summary>
    /// Enumerates all occupied squares and their piece types.
    /// </summary>
    /// <returns>Occupied squares and piece types in square index order, from a1 to h8.</returns>
    public IEnumerable<(Square Square, PieceType PieceType)> EnumeratePieces()
    {
        var occupied = AllPieces;
        while (occupied.IsNotEmpty())
        {
            var square = occupied.GetFirstSquare();
            yield return (square, PieceAt(square));
            occupied &= occupied - 1;
        }
    }

    internal void Initialize(in PositionSetup setup)
    {
        _pieces = setup.Pieces;
        _sideToMove = setup.SideToMove;
        CastlingRights = setup.CastlingRights;
        CastlingLayout = CastlingLayout.Create(in setup);
        SetEnPassantState(setup.EnPassantTarget, hasLegalEnPassant: false);
        HalfmoveClock = setup.HalfmoveClock;
        FullmoveNumber = setup.FullmoveNumber;
        RebuildDerivedBoards();
        UpdateLegalEnPassantTarget();
        ZobristHash = Zobrist.ComputeHash(this);
        PawnKey = Zobrist.ComputePawnKey(this);
    }

    /// <summary>Creates a builder containing this position's source state.</summary>
    /// <returns>A new position builder. Editing it does not change this position.</returns>
    public PositionBuilder ToBuilder()
    {
        var builder = PositionBuilder.CreateEmpty()
            .SetSideToMove(SideToMove)
            .SetCastlingRights(CastlingRights)
            .SetCastlingRook(CastlingRights.WhiteKingside, GetBuilderCastlingRook(CastlingRights.WhiteKingside))
            .SetCastlingRook(CastlingRights.WhiteQueenside, GetBuilderCastlingRook(CastlingRights.WhiteQueenside))
            .SetCastlingRook(CastlingRights.BlackKingside, GetBuilderCastlingRook(CastlingRights.BlackKingside))
            .SetCastlingRook(CastlingRights.BlackQueenside, GetBuilderCastlingRook(CastlingRights.BlackQueenside))
            .SetEnPassantTarget(EnPassantTarget)
            .SetHalfmoveClock(HalfmoveClock)
            .SetFullmoveNumber(FullmoveNumber);
        builder.Pieces = _pieces;
        return builder;
    }

    /// <summary>
    /// Recalculates the legal en passant target square for the side to move.
    /// </summary>
    internal void UpdateLegalEnPassantTarget()
    {
        SetEnPassantState(EnPassantTarget, LegalityChecker.HasLegalEnPassant(this));
    }

    /// <summary>
    /// Creates a deep copy of the current position.
    /// </summary>
    /// <returns>A new <see cref="Position"/> instance with identical state.</returns>
    public Position Clone()
    {
        var clone = new Position(initializeStartingPosition: false);
        clone.CopyFrom(this);
        return clone;
    }

    internal void CopyFrom(Position source)
    {
        _pieces = source._pieces;
        _mailbox = source._mailbox;
        _sideToMove = source._sideToMove;
        CastlingRights = source.CastlingRights;
        CastlingLayout = source.CastlingLayout;
        _enPassantState = source._enPassantState;
        HalfmoveClock = source.HalfmoveClock;
        FullmoveNumber = source.FullmoveNumber;
        ZobristHash = source.ZobristHash;
        PawnKey = source.PawnKey;

        _occupancy = source._occupancy;
        AllPieces = source.AllPieces;
    }
}
