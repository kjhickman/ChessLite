using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using ChessLite.Movement;
using ChessLite.Primitives;

namespace ChessLite.State;

/// <summary>
/// Represents a chess position, including piece placement, side to move, castling rights, and other state.
/// </summary>
/// <remarks>
/// Position state is externally read-only so its derived occupancy, mailbox, and hash data remain consistent.
/// Use <see cref="PositionSetup"/> to edit position source data and build a new playable position.
/// </remarks>
public sealed class Position
{
    #region Fields and Properties

    private Bitboard _whitePawns;
    private Bitboard _whiteKnights;
    private Bitboard _whiteBishops;
    private Bitboard _whiteRooks;
    private Bitboard _whiteQueens;
    private Bitboard _whiteKing;
    private Bitboard _blackPawns;
    private Bitboard _blackKnights;
    private Bitboard _blackBishops;
    private Bitboard _blackRooks;
    private Bitboard _blackQueens;
    private Bitboard _blackKing;

    /// <summary>Gets the bitboard representing the positions of all white pawns.</summary>
    public Bitboard WhitePawns { get => _whitePawns; internal set => _whitePawns = value; }

    /// <summary>Gets the bitboard representing the positions of all white knights.</summary>
    public Bitboard WhiteKnights { get => _whiteKnights; internal set => _whiteKnights = value; }

    /// <summary>Gets the bitboard representing the positions of all white bishops.</summary>
    public Bitboard WhiteBishops { get => _whiteBishops; internal set => _whiteBishops = value; }

    /// <summary>Gets the bitboard representing the positions of all white rooks.</summary>
    public Bitboard WhiteRooks { get => _whiteRooks; internal set => _whiteRooks = value; }

    /// <summary>Gets the bitboard representing the positions of all white queens.</summary>
    public Bitboard WhiteQueens { get => _whiteQueens; internal set => _whiteQueens = value; }

    /// <summary>Gets the bitboard representing the position of the white king.</summary>
    public Bitboard WhiteKing { get => _whiteKing; internal set => _whiteKing = value; }

    /// <summary>Gets the bitboard representing the positions of all black pawns.</summary>
    public Bitboard BlackPawns { get => _blackPawns; internal set => _blackPawns = value; }

    /// <summary>Gets the bitboard representing the positions of all black knights.</summary>
    public Bitboard BlackKnights { get => _blackKnights; internal set => _blackKnights = value; }

    /// <summary>Gets the bitboard representing the positions of all black bishops.</summary>
    public Bitboard BlackBishops { get => _blackBishops; internal set => _blackBishops = value; }

    /// <summary>Gets the bitboard representing the positions of all black rooks.</summary>
    public Bitboard BlackRooks { get => _blackRooks; internal set => _blackRooks = value; }

    /// <summary>Gets the bitboard representing the positions of all black queens.</summary>
    public Bitboard BlackQueens { get => _blackQueens; internal set => _blackQueens = value; }

    /// <summary>Gets the bitboard representing the position of the black king.</summary>
    public Bitboard BlackKing { get => _blackKing; internal set => _blackKing = value; }

    private bool _whiteToMove = true;

    /// <summary>Gets a value indicating whether it is White's turn to move.</summary>
    public bool WhiteToMove => _whiteToMove;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void SetWhiteToMove(bool whiteToMove)
    {
        _whiteToMove = whiteToMove;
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

    private Square GetCastlingRook(CastlingRights right) =>
        CastlingRights.Contains(right) ? CastlingLayout.GetRookSquare(right) : Square.None;

    private Square GetSetupCastlingRook(CastlingRights right) =>
        (CastlingRights.Contains(right) ? CastlingLayout : CastlingLayout.Standard).GetRookSquare(right);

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

    /// <summary>Gets a bitboard representing all white pieces.</summary>
    public Bitboard WhitePieces { get; internal set; }

    /// <summary>Gets a bitboard representing all black pieces.</summary>
    public Bitboard BlackPieces { get; internal set; }

    /// <summary>Gets a bitboard representing all occupied squares.</summary>
    public Bitboard AllPieces { get; internal set; }

    #endregion

    #region Mailbox

    /// <summary>
    /// Array-based board representation mapping each square index (0-63) to the piece type occupying it.
    /// </summary>
    internal readonly PieceType[] Mailbox = new PieceType[64];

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

        Initialize(PositionSetup.CreateInitial());
    }

    /// <summary>
    /// Returns a human-readable string representation of the board.
    /// </summary>
    /// <returns>A string displaying the board with file and rank labels.</returns>
    public override string ToString()
    {
        Span<char> boardArray = stackalloc char[64];

        for (var i = 0; i < 64; i++)
            boardArray[i] = '.';

        PlacePieces(WhitePawns, 'P', ref boardArray);
        PlacePieces(WhiteKnights, 'N', ref boardArray);
        PlacePieces(WhiteBishops, 'B', ref boardArray);
        PlacePieces(WhiteRooks, 'R', ref boardArray);
        PlacePieces(WhiteQueens, 'Q', ref boardArray);
        PlacePieces(WhiteKing, 'K', ref boardArray);

        PlacePieces(BlackPawns, 'p', ref boardArray);
        PlacePieces(BlackKnights, 'n', ref boardArray);
        PlacePieces(BlackBishops, 'b', ref boardArray);
        PlacePieces(BlackRooks, 'r', ref boardArray);
        PlacePieces(BlackQueens, 'q', ref boardArray);
        PlacePieces(BlackKing, 'k', ref boardArray);

        var sb = new StringBuilder();
        sb.AppendLine("  a b c d e f g h");
        sb.AppendLine("  ----------------");
        for (var rank = 7; rank >= 0; rank--)
        {
            sb.Append($"{rank + 1}| ");
            for (var file = 0; file < 8; file++)
            {
                sb.Append(boardArray[rank * 8 + file]);
                sb.Append(' ');
            }
            sb.AppendLine("|");
        }
        sb.AppendLine("  ----------------");
        return sb.ToString();

        void PlacePieces(Bitboard bitboard, char pieceChar, ref Span<char> boardArray)
        {
            for (var i = 0; i < 64; i++)
            {
                if (bitboard.Intersects((Square)i))
                {
                    boardArray[i] = pieceChar;
                }
            }
        }
    }

    /// <summary>
    /// Gets the bitboard for the specified piece type.
    /// </summary>
    /// <param name="pieceType">The piece type to get the bitboard for.</param>
    /// <returns>The bitboard containing pieces of the specified type.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <paramref name="pieceType"/> is <see cref="PieceType.None"/>.</exception>
    public Bitboard GetPieceBitboard(PieceType pieceType)
    {
        return GetMutablePieceBitboard(pieceType);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ref Bitboard GetMutablePieceBitboard(PieceType pieceType)
    {
        switch (pieceType)
        {
            case PieceType.WhitePawn: return ref _whitePawns;
            case PieceType.WhiteKnight: return ref _whiteKnights;
            case PieceType.WhiteBishop: return ref _whiteBishops;
            case PieceType.WhiteRook: return ref _whiteRooks;
            case PieceType.WhiteQueen: return ref _whiteQueens;
            case PieceType.WhiteKing: return ref _whiteKing;
            case PieceType.BlackPawn: return ref _blackPawns;
            case PieceType.BlackKnight: return ref _blackKnights;
            case PieceType.BlackBishop: return ref _blackBishops;
            case PieceType.BlackRook: return ref _blackRooks;
            case PieceType.BlackQueen: return ref _blackQueens;
            case PieceType.BlackKing: return ref _blackKing;
            default: throw new InvalidOperationException("No matching piece found for given piece type.");
        }
    }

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

        return Mailbox[(int)square];
    }

    /// <summary>Gets the squares attacked by the specified side in the current position.</summary>
    /// <param name="forWhite"><see langword="true"/> for White's attacks. Otherwise, returns Black's attacks.</param>
    /// <returns>The union of the side's attacked squares.</returns>
    /// <remarks>Includes attacks by pinned pieces and attacks on friendly pieces. Does not check move legality.</remarks>
    public Bitboard GetAttacks(bool forWhite) => AttackGeneration.CalculateAttacks(this, forWhite);

    /// <summary>Determines whether the specified side attacks a square in the current position.</summary>
    /// <param name="square">The square to test.</param>
    /// <param name="byWhite"><see langword="true"/> to test White's attacks. Otherwise, tests Black's attacks.</param>
    /// <returns><see langword="true"/> if the side attacks the square. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>Includes attacks by pinned pieces and attacks on friendly pieces. Does not check move legality.</remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="square"/> is not a valid board square.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsSquareAttacked(Square square, bool byWhite)
    {
        Attacks.ValidateSquare(square);
        return AttackGeneration.IsSquareAttacked(this, square, byWhite);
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
    /// <param name="moves">The span to write the legal tactical moves to. Should have a minimum size of 218.</param>
    /// <returns>The number of legal tactical moves written to the span.</returns>
    /// <remarks>
    /// Includes captures, en passant, and every promotion, whether or not it captures.
    /// Omits quiet moves, double pawn pushes and castling. Together with <see cref="WriteLegalQuietMoves(Span{Move})"/>,
    /// covers every legal move exactly once.
    /// </remarks>
    public int WriteLegalTacticalMoves(Span<Move> moves) => MoveGeneration.GenerateLegalTacticalMoves(this, moves);

    /// <summary>Writes the legal quiet moves of the side to move to the specified span.</summary>
    /// <param name="moves">The span to write the legal quiet moves to. Should have a minimum size of 218.</param>
    /// <returns>The number of legal quiet moves written to the span.</returns>
    /// <remarks>
    /// Includes non-capturing moves that are not promotions, such as pawn pushes, double pawn pushes, piece moves and castling.
    /// Omits captures, en passant and every promotion. Together with <see cref="WriteLegalTacticalMoves(Span{Move})"/>,
    /// covers every legal move exactly once.
    /// </remarks>
    public int WriteLegalQuietMoves(Span<Move> moves) => MoveGeneration.GenerateLegalQuietMoves(this, moves);

    [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowNullMove(string paramName) => throw new ArgumentException("Move cannot be a null move.", paramName);

    internal void UpdateCombinedBitboards()
    {
        WhitePieces = WhitePawns | WhiteKnights | WhiteBishops | WhiteRooks | WhiteQueens | WhiteKing;
        BlackPieces = BlackPawns | BlackKnights | BlackBishops | BlackRooks | BlackQueens | BlackKing;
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

    internal void Initialize(PositionSetup setup)
    {
        WhitePawns = setup.WhitePawns;
        WhiteKnights = setup.WhiteKnights;
        WhiteBishops = setup.WhiteBishops;
        WhiteRooks = setup.WhiteRooks;
        WhiteQueens = setup.WhiteQueens;
        WhiteKing = setup.WhiteKing;
        BlackPawns = setup.BlackPawns;
        BlackKnights = setup.BlackKnights;
        BlackBishops = setup.BlackBishops;
        BlackRooks = setup.BlackRooks;
        BlackQueens = setup.BlackQueens;
        BlackKing = setup.BlackKing;
        SetWhiteToMove(setup.WhiteToMove);
        CastlingRights = setup.CastlingRights;
        CastlingLayout = CastlingLayout.Create(setup);
        SetEnPassantState(setup.EnPassantTarget, hasLegalEnPassant: false);
        HalfmoveClock = setup.HalfmoveClock;
        FullmoveNumber = setup.FullmoveNumber;
        UpdateCombinedBitboards();
        UpdateMailbox();
        UpdateLegalEnPassantTarget();
        ZobristHash = Zobrist.ComputeHash(this);
        PawnKey = Zobrist.ComputePawnKey(this);
    }

    /// <summary>Creates an editable setup containing this position's source state.</summary>
    /// <returns>A new position setup.</returns>
    public PositionSetup ToSetup()
    {
        var setup = PositionSetup.CreateEmpty();
        setup.WhitePawns = WhitePawns;
        setup.WhiteKnights = WhiteKnights;
        setup.WhiteBishops = WhiteBishops;
        setup.WhiteRooks = WhiteRooks;
        setup.WhiteQueens = WhiteQueens;
        setup.WhiteKing = WhiteKing;
        setup.BlackPawns = BlackPawns;
        setup.BlackKnights = BlackKnights;
        setup.BlackBishops = BlackBishops;
        setup.BlackRooks = BlackRooks;
        setup.BlackQueens = BlackQueens;
        setup.BlackKing = BlackKing;
        setup.WhiteToMove = WhiteToMove;
        setup.CastlingRights = CastlingRights;
        setup.WhiteKingsideRook = GetSetupCastlingRook(CastlingRights.WhiteKingside);
        setup.WhiteQueensideRook = GetSetupCastlingRook(CastlingRights.WhiteQueenside);
        setup.BlackKingsideRook = GetSetupCastlingRook(CastlingRights.BlackKingside);
        setup.BlackQueensideRook = GetSetupCastlingRook(CastlingRights.BlackQueenside);
        setup.EnPassantTarget = EnPassantTarget;
        setup.HalfmoveClock = HalfmoveClock;
        setup.FullmoveNumber = FullmoveNumber;
        return setup;
    }

    /// <summary>
    /// Recalculates the legal en passant target square for the side to move.
    /// </summary>
    internal void UpdateLegalEnPassantTarget()
    {
        SetEnPassantState(EnPassantTarget, LegalityChecker.HasLegalEnPassant(this));
    }

    /// <summary>
    /// Rebuilds the mailbox array from the current bitboard state.
    /// </summary>
    internal void UpdateMailbox()
    {
        Array.Fill(Mailbox, PieceType.None);
        SetMailboxForPieces(WhitePawns, PieceType.WhitePawn);
        SetMailboxForPieces(WhiteKnights, PieceType.WhiteKnight);
        SetMailboxForPieces(WhiteBishops, PieceType.WhiteBishop);
        SetMailboxForPieces(WhiteRooks, PieceType.WhiteRook);
        SetMailboxForPieces(WhiteQueens, PieceType.WhiteQueen);
        SetMailboxForPieces(WhiteKing, PieceType.WhiteKing);
        SetMailboxForPieces(BlackPawns, PieceType.BlackPawn);
        SetMailboxForPieces(BlackKnights, PieceType.BlackKnight);
        SetMailboxForPieces(BlackBishops, PieceType.BlackBishop);
        SetMailboxForPieces(BlackRooks, PieceType.BlackRook);
        SetMailboxForPieces(BlackQueens, PieceType.BlackQueen);
        SetMailboxForPieces(BlackKing, PieceType.BlackKing);
    }

    private void SetMailboxForPieces(Bitboard bb, PieceType pieceType)
    {
        while (bb != 0)
        {
            var square = bb.GetFirstSquare();
            Mailbox[(int)square] = pieceType;
            bb &= bb - 1;
        }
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
        _whitePawns = source._whitePawns;
        _whiteKnights = source._whiteKnights;
        _whiteBishops = source._whiteBishops;
        _whiteRooks = source._whiteRooks;
        _whiteQueens = source._whiteQueens;
        _whiteKing = source._whiteKing;
        _blackPawns = source._blackPawns;
        _blackKnights = source._blackKnights;
        _blackBishops = source._blackBishops;
        _blackRooks = source._blackRooks;
        _blackQueens = source._blackQueens;
        _blackKing = source._blackKing;

        _whiteToMove = source._whiteToMove;
        CastlingRights = source.CastlingRights;
        CastlingLayout = source.CastlingLayout;
        _enPassantState = source._enPassantState;
        HalfmoveClock = source.HalfmoveClock;
        FullmoveNumber = source.FullmoveNumber;
        ZobristHash = source.ZobristHash;
        PawnKey = source.PawnKey;

        WhitePieces = source.WhitePieces;
        BlackPieces = source.BlackPieces;
        AllPieces = source.AllPieces;

        Array.Copy(source.Mailbox, Mailbox, 64);
    }
}
