using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite;

/// <summary>
/// Represents a chess game with move history, position state, and game state tracking.
/// </summary>
public class Game
{
    private const int ThreefoldRepetitionCount = 3;
    private const int FivefoldRepetitionCount = 5;
    private const int FiftyMoveRuleHalfmoves = 100;
    private const int SeventyFiveMoveRuleHalfmoves = 150;
    private const ulong DarkSquares = 0xAA55AA55AA55AA55UL;

    private MoveExecutor _moveExecutor;
    private ulong[] _repetitionTable;
    private int _currentPly;

    /// <summary>
    /// Gets the live, externally read-only position of the chess game.
    /// </summary>
    /// <remarks>Call <see cref="Position.Clone"/> to retain a snapshot that will not change with the game.</remarks>
    public Position Position { get; private set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="Game"/> class with the starting position.
    /// </summary>
    public Game()
    {
        Position = new Position();
        _moveExecutor = new MoveExecutor();
        _repetitionTable = new ulong[512];
        ResetRepetitionTable();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Game"/> class with the starting position and specified history capacity.
    /// </summary>
    /// <param name="historyCapacity">The number of plies to reserve in move and repetition history.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="historyCapacity"/> is negative or too large.</exception>
    public Game(int historyCapacity)
    {
        if (historyCapacity < 0 || historyCapacity >= Array.MaxLength)
        {
            throw new ArgumentOutOfRangeException(nameof(historyCapacity));
        }

        Position = new Position();
        _moveExecutor = new MoveExecutor(historyCapacity);
        _repetitionTable = new ulong[historyCapacity + 1];
        ResetRepetitionTable();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Game"/> class with a copy of the specified position.
    /// </summary>
    /// <param name="position">The initial position.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="position"/> is <see langword="null"/>.</exception>
    public Game(Position position)
    {
        ArgumentNullException.ThrowIfNull(position);
        Position = position.Clone();
        _moveExecutor = new MoveExecutor();
        _repetitionTable = new ulong[512];
        ResetRepetitionTable();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Game"/> class with a copy of the specified position and history capacity.
    /// </summary>
    /// <param name="position">The initial position.</param>
    /// <param name="historyCapacity">The number of plies to reserve in move and repetition history.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="position"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="historyCapacity"/> is negative or too large.</exception>
    public Game(Position position, int historyCapacity)
    {
        ArgumentNullException.ThrowIfNull(position);
        if (historyCapacity < 0 || historyCapacity >= Array.MaxLength)
        {
            throw new ArgumentOutOfRangeException(nameof(historyCapacity));
        }

        Position = position.Clone();
        _moveExecutor = new MoveExecutor(historyCapacity);
        _repetitionTable = new ulong[historyCapacity + 1];
        ResetRepetitionTable();
    }

    private Game(Position position, MoveExecutor moveExecutor, ulong[] repetitionTable, int currentPly)
    {
        Position = position;
        _moveExecutor = moveExecutor;
        _repetitionTable = repetitionTable;
        _currentPly = currentPly;
    }

    /// <summary>
    /// Creates a deep copy of the current game, including position, move history, and repetition state.
    /// </summary>
    /// <returns>A new <see cref="Game"/> instance with identical state.</returns>
    public Game Clone()
    {
        var repetitionTable = new ulong[_repetitionTable.Length];
        Array.Copy(_repetitionTable, repetitionTable, _currentPly);
        return new Game(Position.Clone(), _moveExecutor.Clone(), repetitionTable, _currentPly);
    }

    /// <summary>
    /// Writes all legal moves for the current position to the specified span.
    /// </summary>
    /// <param name="moves">The span to write the legal moves to. Should have a minimum size of 218.</param>
    /// <returns>The number of legal moves written to the span.</returns>
    public int WriteLegalMoves(Span<Move> moves)
    {
        return MoveGeneration.GenerateLegalMoves(Position, moves);
    }

    /// <summary>
    /// Writes the legal captures for the current position to the specified span.
    /// </summary>
    /// <remarks>
    /// Includes en passant and capturing promotions. Omits quiet moves, castling and non-capturing promotions.
    /// Intended for quiescence search.
    /// </remarks>
    /// <param name="moves">The span to write the legal captures to. Should have a minimum size of 218.</param>
    /// <returns>The number of legal captures written to the span.</returns>
    public int WriteLegalCaptures(Span<Move> moves)
    {
        return MoveGeneration.GenerateLegalCaptures(Position, moves);
    }

    /// <summary>
    /// Writes the legal tactical moves for the current position to the specified span.
    /// </summary>
    /// <remarks>
    /// Includes captures, en passant, and every promotion, whether or not it captures.
    /// Omits quiet moves, double pawn pushes and castling. Together with <see cref="WriteLegalQuietMoves(Span{Move})"/>,
    /// covers every legal move exactly once.
    /// </remarks>
    /// <param name="moves">The span to write the legal tactical moves to. Should have a minimum size of 218.</param>
    /// <returns>The number of legal tactical moves written to the span.</returns>
    public int WriteLegalTacticalMoves(Span<Move> moves)
    {
        return MoveGeneration.GenerateLegalTacticalMoves(Position, moves);
    }

    /// <summary>
    /// Writes the legal quiet moves for the current position to the specified span.
    /// </summary>
    /// <remarks>
    /// Includes non-capturing moves that are not promotions, such as pawn pushes, double pawn pushes, piece moves and castling.
    /// Omits captures, en passant and every promotion. Together with <see cref="WriteLegalTacticalMoves(Span{Move})"/>,
    /// covers every legal move exactly once.
    /// </remarks>
    /// <param name="moves">The span to write the legal quiet moves to. Should have a minimum size of 218.</param>
    /// <returns>The number of legal quiet moves written to the span.</returns>
    public int WriteLegalQuietMoves(Span<Move> moves)
    {
        return MoveGeneration.GenerateLegalQuietMoves(Position, moves);
    }

    /// <summary>
    /// Determines whether the side to move has at least one legal move in the current position.
    /// </summary>
    /// <returns><see langword="true"/> if a legal move exists. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Stops at the first legal move found and does not allocate. Use this instead of counting legal moves
    /// when only checkmate or stalemate matters.
    /// </remarks>
    public bool HasAnyLegalMove()
    {
        return MoveGeneration.HasLegalMove(Position);
    }

    /// <summary>
    /// Writes all legal moves from the specified square to the specified span.
    /// </summary>
    /// <param name="from">The source square to filter by.</param>
    /// <param name="moves">The span to write the matching legal moves to.</param>
    /// <returns>The number of matching legal moves written to the span.</returns>
    public int WriteLegalMovesFrom(Square from, Span<Move> moves)
    {
        Span<Move> legalMoves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var count = MoveGeneration.GenerateLegalMoves(Position, legalMoves);
        var written = 0;

        for (var i = 0; i < count; i++)
        {
            var move = legalMoves[i];
            if (move.From == from)
            {
                moves[written++] = move;
            }
        }

        return written;
    }

    /// <summary>
    /// Gets the legal move matching the specified source, destination, and promotion piece.
    /// </summary>
    /// <param name="from">The source square.</param>
    /// <param name="to">The destination square.</param>
    /// <param name="promotion">The promotion piece, or <see cref="PromotedPieceType.None"/> for non-promotion moves.</param>
    /// <param name="move">The matching legal move, or <see cref="Move.NullMove"/> if no match was found.</param>
    /// <returns><c>true</c> if a matching legal move was found; otherwise, <c>false</c>.</returns>
    /// <remarks>
    /// Validates only the specified candidate and does not generate the other legal moves.
    /// Returns <c>false</c> for squares that are not on the board instead of throwing.
    /// A king move of two or more files to its castling square matches the castle, even when that square holds the castling rook.
    /// A Chess960 castle that moves its king one file, or not at all, has no squares of its own:
    /// a king step with the same squares matches the king step, and the castle never matches.
    /// <see cref="TryParseUciMove(ReadOnlySpan{char}, bool, out Move)"/> matches it by its rook's square,
    /// and <see cref="TryMakeMove(Move)"/> by its castle type.
    /// </remarks>
    public bool TryGetLegalMove(Square from, Square to, PromotedPieceType promotion, out Move move)
    {
        return MoveGeneration.TryGetLegalMove(Position, from, to, promotion, out move);
    }

    /// <summary>
    /// Parses a move in strict lowercase UCI notation and gets the matching legal move for the current position without playing it.
    /// </summary>
    /// <param name="uciMove">The UCI move text, for example <c>e2e4</c> or <c>e7e8q</c>.</param>
    /// <param name="move">
    /// The matching legal move, equal to the one produced by <see cref="WriteLegalMoves(Span{Move})"/>,
    /// or <see cref="Move.NullMove"/> if <paramref name="uciMove"/> is malformed or not legal in the current position.
    /// </param>
    /// <returns><see langword="true"/> if a matching legal move was found; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Does not change the game, does not allocate, and does not throw.
    /// A castle is written as its king's square followed by the king's destination, for example <c>e1g1</c>, and matches
    /// as <see cref="TryGetLegalMove(Square, Square, PromotedPieceType, out Move)"/> describes.
    /// </remarks>
    public bool TryParseUciMove(ReadOnlySpan<char> uciMove, out Move move)
    {
        return TryParseUciMove(uciMove, chess960: false, out move);
    }

    /// <summary>
    /// Parses a move in strict lowercase UCI notation, in standard or Chess960 form, and gets the matching legal move
    /// for the current position without playing it.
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
    /// or <see cref="Move.NullMove"/> if <paramref name="uciMove"/> is malformed or not legal in the current position.
    /// </param>
    /// <returns><see langword="true"/> if a matching legal move was found; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Does not change the game, does not allocate, and does not throw.
    /// Moves other than castles read the same in both forms. <see cref="Uci.Format(Move, bool)"/> writes each form.
    /// </remarks>
    public bool TryParseUciMove(ReadOnlySpan<char> uciMove, bool chess960, out Move move)
    {
        if (!UciParser.TryParse(uciMove, out var from, out var to, out var promotion))
        {
            move = Move.NullMove;
            return false;
        }

        if (!chess960)
        {
            return TryGetLegalMove(from, to, promotion, out move);
        }

        if (promotion == PromotedPieceType.None && MoveGeneration.TryGetLegalCastleWithRook(Position, from, to, out move))
        {
            return true;
        }

        if (TryGetLegalMove(from, to, promotion, out move)
            && move.SpecialMoveType is not (SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle))
        {
            return true;
        }

        move = Move.NullMove;
        return false;
    }

    /// <summary>
    /// Gets an enumerable collection of all legal moves for the current position.
    /// </summary>
    /// <returns>An enumerable collection of legal moves.</returns>
    public IEnumerable<Move> GetLegalMoves()
    {
        var moves = new Move[218];
        var count = MoveGeneration.GenerateLegalMoves(Position, moves);
        for (var i = 0; i < count; i++)
        {
            yield return moves[i];
        }
    }

    /// <summary>
    /// Gets an enumerable collection of all moves made in the game. Ordered from first to last.
    /// </summary>
    /// <returns>An enumerable collection of moves from the game history.</returns>
    public IEnumerable<Move> GetMoveHistory()
    {
        return _moveExecutor.GetMoveHistory();
    }

    /// <summary>
    /// Validates and makes a move on the board.
    /// </summary>
    /// <param name="move">The move to make.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="move"/> is not legal in the current position.</exception>
    public void MakeMove(Move move)
    {
        if (!TryMakeMove(move))
        {
            throw new ArgumentException("Move is not legal in the current position.", nameof(move));
        }
    }

    /// <summary>Validates and makes a move and reports the piece changes.</summary>
    /// <param name="move">The move to make.</param>
    /// <param name="delta">The piece changes from making the legal move.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="move"/> is not legal in the current position.</exception>
    public void MakeMove(Move move, out MoveDelta delta)
    {
        if (!TryMakeMove(move, out delta))
        {
            throw new ArgumentException("Move is not legal in the current position.", nameof(move));
        }
    }

    /// <summary>
    /// Attempts to validate and make a move on the board.
    /// </summary>
    /// <param name="move">The move to make.</param>
    /// <returns><see langword="true"/> when the move was legal and made; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// A castling move matches the legal castle with the same king squares and castle type, so a Chess960 castle
    /// is never taken for a king step that shares its squares. Any other move matches by its squares and promotion piece.
    /// </remarks>
    public bool TryMakeMove(Move move)
    {
        if (!TryResolveMove(move, out var legalMove))
        {
            return false;
        }

        MakeMoveUnchecked(legalMove);
        return true;
    }

    /// <summary>Attempts to validate and make a move and reports the piece changes.</summary>
    /// <param name="move">The move to make.</param>
    /// <param name="delta">The piece changes from making the legal move, or <see cref="MoveDelta.Empty"/> if the move is illegal.</param>
    /// <returns><see langword="true"/> if the move was made. Otherwise, <see langword="false"/> and the game is unchanged.</returns>
    public bool TryMakeMove(Move move, out MoveDelta delta)
    {
        if (!TryResolveMove(move, out var legalMove))
        {
            delta = MoveDelta.Empty;
            return false;
        }

        MakeMoveUnchecked(legalMove, out delta);
        return true;
    }

    private bool TryResolveMove(Move move, out Move legalMove)
    {
        if (move == Move.NullMove)
        {
            legalMove = Move.NullMove;
            return false;
        }

        if (move.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle)
        {
            return MoveGeneration.TryGetLegalCastle(Position, move, out legalMove);
        }

        return TryGetLegalMove(move.From, move.To, move.PromotedPieceType, out legalMove);
    }

    /// <summary>
    /// Makes a trusted legal move without validating it again.
    /// </summary>
    /// <param name="legalMove">A legal move generated for the current position.</param>
    /// <remarks>
    /// This method is intended for search code. Passing an illegal, stale, or malformed move can corrupt game state.
    /// </remarks>
    public void MakeMoveUnchecked(Move legalMove)
    {
        EnsureRepetitionTableCapacity();
        _moveExecutor.MakeMove(Position, legalMove);
        _repetitionTable[_currentPly++] = Position.ZobristHash;
    }

    /// <summary>Makes a trusted legal move without validating it again and reports the piece changes.</summary>
    /// <param name="legalMove">A legal move generated for the current position.</param>
    /// <param name="delta">The piece changes from making the move.</param>
    /// <remarks>
    /// This method is intended for search code. Passing an illegal, stale, or malformed move can corrupt game state.
    /// </remarks>
    public void MakeMoveUnchecked(Move legalMove, out MoveDelta delta)
    {
        MakeMoveUnchecked(legalMove);
        delta = MoveDelta.FromCanonicalMove(legalMove);
    }

    /// <summary>
    /// Makes a null move, passing the turn without moving a piece, when the current side is not in check.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the current side is in check.</exception>
    public void MakeNullMove()
    {
        if (IsInCheck())
        {
            throw new InvalidOperationException("A null move cannot be made while the current side is in check.");
        }

        MakeNullMoveUnchecked();
    }

    /// <summary>Makes a null move when the current side is not in check and reports an empty delta.</summary>
    /// <param name="delta"><see cref="MoveDelta.Empty"/> because a null move does not change any pieces.</param>
    /// <exception cref="InvalidOperationException">Thrown when the current side is in check.</exception>
    public void MakeNullMove(out MoveDelta delta)
    {
        MakeNullMove();
        delta = MoveDelta.Empty;
    }

    /// <summary>
    /// Makes a trusted null move without checking whether the current side is in check.
    /// </summary>
    /// <remarks>
    /// This method is intended for search code that has already established that the current side is not in check.
    /// </remarks>
    public void MakeNullMoveUnchecked()
    {
        EnsureRepetitionTableCapacity();
        _moveExecutor.MakeNullMove(Position);
        _repetitionTable[_currentPly++] = Position.ZobristHash;
    }

    /// <summary>Makes a trusted null move without checking for check and reports an empty delta.</summary>
    /// <param name="delta"><see cref="MoveDelta.Empty"/> because a null move does not change any pieces.</param>
    /// <remarks>This method is intended for search code that has already established that the current side is not in check.</remarks>
    public void MakeNullMoveUnchecked(out MoveDelta delta)
    {
        MakeNullMoveUnchecked();
        delta = MoveDelta.Empty;
    }

    /// <summary>
    /// Determines whether the current position is a repetition for search purposes.
    /// A position repeating once strictly after the search root, or twice before or at the root,
    /// is considered a search repetition. Null moves create a repetition-history boundary.
    /// </summary>
    /// <param name="plyFromRoot">The number of plies from the search root to the current position.</param>
    /// <returns><c>true</c> if the current position is a search repetition; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="plyFromRoot"/> is negative or exceeds the available history.
    /// </exception>
    public bool IsSearchRepetition(int plyFromRoot)
    {
        if (plyFromRoot < 0 || plyFromRoot >= _currentPly)
        {
            throw new ArgumentOutOfRangeException(nameof(plyFromRoot));
        }

        return IsRepetition(plyFromRoot);
    }

    /// <summary>
    /// Determines whether the current position is a rule draw for search purposes:
    /// a search repetition as defined by <see cref="IsSearchRepetition(int)"/>,
    /// a halfmove clock of 100 or more where the side to move is not checkmated,
    /// or material that cannot deliver checkmate.
    /// </summary>
    /// <remarks>
    /// Legal moves are generated only when the halfmove clock is 100 or more and the side to move is in check,
    /// to tell checkmate from a fifty-move draw. Checkmate and stalemate are otherwise not reported;
    /// search code detects them from its own move generation.
    /// An active null move bounds the repetition history but does not suspend the fifty-move or insufficient-material rules.
    /// </remarks>
    /// <param name="plyFromRoot">The number of plies from the search root to the current position.</param>
    /// <returns><c>true</c> if the current position is a rule draw for search purposes; otherwise, <c>false</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="plyFromRoot"/> is negative or exceeds the available history.
    /// </exception>
    public bool IsSearchDraw(int plyFromRoot)
    {
        if (plyFromRoot < 0 || plyFromRoot >= _currentPly)
        {
            throw new ArgumentOutOfRangeException(nameof(plyFromRoot));
        }

        if (IsInsufficientMaterial() || IsRepetition(plyFromRoot))
        {
            return true;
        }

        if (Position.HalfmoveClock < FiftyMoveRuleHalfmoves)
        {
            return false;
        }

        if (!IsInCheck())
        {
            return true;
        }

        return MoveGeneration.HasLegalMove(Position);
    }

    /// <summary>
    /// Parses a move in UCI notation and applies it if it is legal.
    /// </summary>
    /// <param name="uciMove">The UCI move string.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="uciMove"/> is malformed or not legal in the current position.</exception>
    public void MakeUciMove(ReadOnlySpan<char> uciMove)
    {
        MakeUciMove(uciMove, chess960: false);
    }

    /// <summary>
    /// Parses a move in UCI notation, in standard or Chess960 form, and applies it if it is legal.
    /// </summary>
    /// <param name="uciMove">The UCI move string.</param>
    /// <param name="chess960">
    /// <see langword="true"/> to read a castle as its king's square followed by its castling rook's square, for example
    /// <c>b1a1</c>, as <see cref="TryParseUciMove(ReadOnlySpan{char}, bool, out Move)"/> describes.
    /// </param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="uciMove"/> is malformed or not legal in the current position.</exception>
    public void MakeUciMove(ReadOnlySpan<char> uciMove, bool chess960)
    {
        if (!TryParseUciMove(uciMove, chess960, out var legalMove))
        {
            ThrowInvalidUciMove(nameof(uciMove));
        }

        MakeMoveUnchecked(legalMove);
    }

    /// <summary>Parses and makes a legal move in UCI notation and reports the piece changes.</summary>
    /// <param name="uciMove">The UCI move string.</param>
    /// <param name="delta">The piece changes from making the legal move.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="uciMove"/> is malformed or not legal in the current position.</exception>
    public void MakeUciMove(ReadOnlySpan<char> uciMove, out MoveDelta delta)
    {
        MakeUciMove(uciMove, chess960: false, out delta);
    }

    /// <summary>
    /// Parses and makes a legal move in UCI notation, in standard or Chess960 form, and reports the piece changes.
    /// </summary>
    /// <param name="uciMove">The UCI move string.</param>
    /// <param name="chess960">
    /// <see langword="true"/> to read a castle as its king's square followed by its castling rook's square, for example
    /// <c>b1a1</c>, as <see cref="TryParseUciMove(ReadOnlySpan{char}, bool, out Move)"/> describes.
    /// </param>
    /// <param name="delta">The piece changes from making the legal move.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="uciMove"/> is malformed or not legal in the current position.</exception>
    public void MakeUciMove(ReadOnlySpan<char> uciMove, bool chess960, out MoveDelta delta)
    {
        if (!TryParseUciMove(uciMove, chess960, out var legalMove))
        {
            ThrowInvalidUciMove(nameof(uciMove));
        }

        MakeMoveUnchecked(legalMove, out delta);
    }

    [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowInvalidUciMove(string paramName) =>
        throw new ArgumentException("UCI move is malformed or not legal in the current position.", paramName);

    /// <summary>
    /// Parses a move in SAN notation and applies it if it is legal.
    /// </summary>
    /// <param name="sanMove">The SAN move string.</param>
    /// <exception cref="ArgumentException">Thrown when the move is not legal for the current position.</exception>
    public void MakeSanMove(ReadOnlySpan<char> sanMove)
    {
        var move = PgnParser.MatchSanMove(Position, sanMove);
        MakeMoveUnchecked(move);
    }

    /// <summary>Parses and makes a legal move in SAN notation and reports the piece changes.</summary>
    /// <param name="sanMove">The SAN move string.</param>
    /// <param name="delta">The piece changes from making the legal move.</param>
    /// <exception cref="ArgumentException">Thrown when the move is not legal for the current position.</exception>
    public void MakeSanMove(ReadOnlySpan<char> sanMove, out MoveDelta delta)
    {
        var move = PgnParser.MatchSanMove(Position, sanMove);
        MakeMoveUnchecked(move, out delta);
    }

    /// <summary>
    /// Undoes the last move made on the board and restores the previous position.
    /// </summary>
    public void UndoMove()
    {
        _moveExecutor.UndoMove(Position);
        _currentPly--;
    }

    /// <summary>Undoes the last move and reports the piece changes that restore the previous position.</summary>
    /// <param name="delta">The reverse of the original move's delta, or <see cref="MoveDelta.Empty"/> for a null move.</param>
    /// <exception cref="InvalidOperationException">Thrown when there are no moves to undo.</exception>
    public void UndoMove(out MoveDelta delta)
    {
        var undoneMove = _moveExecutor.LastMoveOrNull;
        UndoMove();
        delta = MoveDelta.FromCanonicalMove(undoneMove).Reverse();
    }

    /// <summary>
    /// Resets the game to a copy of a new position, clearing the move history and repetition table.
    /// </summary>
    /// <param name="position">The new position to set.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="position"/> is <see langword="null"/>.</exception>
    public void ResetPosition(Position position)
    {
        ArgumentNullException.ThrowIfNull(position);
        ResetPositionOwned(position.Clone());
    }

    internal void ResetPositionOwned(Position position)
    {
        Position = position;
        _moveExecutor.ClearMoveHistory();
        ResetRepetitionTable();
    }

    internal void ResetPositionCopiedFrom(Position source)
    {
        Position.CopyFrom(source);
        _moveExecutor.ClearMoveHistory();
        ResetRepetitionTable();
    }

    internal void ResetRepetitionTable()
    {
        _currentPly = 1;
        _repetitionTable[0] = Position.ZobristHash;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void EnsureRepetitionTableCapacity()
    {
        if (_currentPly < _repetitionTable.Length)
        {
            return;
        }

        Array.Resize(ref _repetitionTable, checked(_repetitionTable.Length * 2));
    }

    /// <summary>
    /// Determines whether the current side to move is in check.
    /// </summary>
    /// <returns><c>true</c> if the current side to move is in check; otherwise, <c>false</c>.</returns>
    public bool IsInCheck()
    {
        var kingSquare = Position.WhiteToMove ? Position.WhiteKing.GetFirstSquare() : Position.BlackKing.GetFirstSquare();
        return AttackGeneration.IsSquareAttacked(Position, kingSquare, byWhite: !Position.WhiteToMove);
    }

    /// <summary>Determines whether the opposing king would be in check after a move without changing the game.</summary>
    /// <param name="move">A trusted legal move for the current side to move.</param>
    /// <returns><see langword="true"/> if the moving side would attack the opposing king after the move. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Does not validate move legality. On a structurally valid setup, a check that already exists counts if it persists after the move.
    /// </remarks>
    /// <exception cref="ArgumentException"><paramref name="move"/> is <see cref="Move.NullMove"/>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool GivesCheck(Move move) => Position.GivesCheck(move);

    /// <summary>
    /// Gets status information that depends only on the current position.
    /// </summary>
    /// <returns>The current position status.</returns>
    public PositionStatus GetPositionStatus()
    {
        var hasLegalMoves = MoveGeneration.HasLegalMove(Position);
        return new PositionStatus(IsInCheck(), hasLegalMoves, IsInsufficientMaterial());
    }

    /// <summary>
    /// Determines whether one side lacks the material to checkmate by any series of legal moves.
    /// </summary>
    /// <param name="side">The side whose mating material is judged.</param>
    /// <returns><see langword="true"/> if <paramref name="side"/> cannot checkmate. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// A lone king cannot checkmate. A king with one knight, or with bishops on one square color only, cannot checkmate a lone king.
    /// Bishops on one square color also cannot checkmate a king whose only other pieces are bishops on that same color.
    /// Any other material can checkmate. <see cref="PositionStatus.HasInsufficientMaterial"/>
    /// is the two-sided check, which is <see langword="true"/> when neither side can checkmate. Does not allocate.
    /// </remarks>
    public bool HasInsufficientMaterial(PlayerColor side)
    {
        var white = side == PlayerColor.White;
        var army = white ? Position.WhitePieces & ~Position.WhiteKing : Position.BlackPieces & ~Position.BlackKing;
        var knights = white ? Position.WhiteKnights : Position.BlackKnights;
        var bishops = white ? Position.WhiteBishops : Position.BlackBishops;
        var defenderArmy = white ? Position.BlackPieces & ~Position.BlackKing : Position.WhitePieces & ~Position.WhiteKing;
        var defenderBishops = white ? Position.BlackBishops : Position.WhiteBishops;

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

    /// <summary>
    /// Gets the number of occurrences of the current position in the available repetition history.
    /// The current position is included in the count, and null moves create a history boundary.
    /// </summary>
    /// <returns>The number of occurrences of the current position.</returns>
    public int GetRepetitionCount()
    {
        return CountRepetitions(int.MaxValue);
    }

    /// <summary>
    /// Gets the draw claims currently available to the side to move.
    /// Claimable draws do not automatically end the game.
    /// </summary>
    /// <returns>The available draw claims, or <see cref="DrawClaim.None"/>.</returns>
    public DrawClaim GetCurrentDrawClaims()
    {
        if (_moveExecutor.HasActiveNullMove
            || Position.HalfmoveClock >= SeventyFiveMoveRuleHalfmoves
            || IsInsufficientMaterial())
        {
            return DrawClaim.None;
        }

        var repetitionCount = CountRepetitions(FivefoldRepetitionCount);
        if (repetitionCount >= FivefoldRepetitionCount)
        {
            return DrawClaim.None;
        }

        var claims = DrawClaim.None;
        if (repetitionCount >= ThreefoldRepetitionCount)
        {
            claims |= DrawClaim.ThreefoldRepetition;
        }
        if (Position.HalfmoveClock >= FiftyMoveRuleHalfmoves)
        {
            claims |= DrawClaim.FiftyMoveRule;
        }

        if (claims == DrawClaim.None)
        {
            return DrawClaim.None;
        }

        return MoveGeneration.HasLegalMove(Position) ? claims : DrawClaim.None;
    }

    /// <summary>
    /// Gets the draw claims that would become available after the specified intended move.
    /// </summary>
    /// <param name="legalMove">
    /// A legal move for the current position. The move is trusted and is not validated again.
    /// </param>
    /// <returns>The draw claims produced by the intended move, or <see cref="DrawClaim.None"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="legalMove"/> is a null move.</exception>
    public DrawClaim GetProspectiveDrawClaims(Move legalMove)
    {
        if (legalMove == Move.NullMove)
        {
            throw new ArgumentException("An intended game move cannot be a null move.", nameof(legalMove));
        }

        if (_moveExecutor.HasActiveNullMove
            || Position.HalfmoveClock >= SeventyFiveMoveRuleHalfmoves
            || IsInsufficientMaterial()
            || CountRepetitions(FivefoldRepetitionCount) >= FivefoldRepetitionCount)
        {
            return DrawClaim.None;
        }

        MakeMoveUnchecked(legalMove);
        try
        {
            var claims = DrawClaim.None;
            if (CountRepetitions(ThreefoldRepetitionCount) >= ThreefoldRepetitionCount)
            {
                claims |= DrawClaim.ThreefoldRepetition;
            }
            if (Position.HalfmoveClock >= FiftyMoveRuleHalfmoves)
            {
                claims |= DrawClaim.FiftyMoveRule;
            }

            return claims;
        }
        finally
        {
            UndoMove();
        }
    }

    /// <summary>
    /// Gets the outcome when the game has ended automatically under the rules of chess.
    /// Claimable draws are not treated as automatic outcomes.
    /// </summary>
    /// <returns>The game outcome, or <see langword="null"/> if the game is ongoing.</returns>
    public GameOutcome? GetOutcome()
    {
        if (IsInsufficientMaterial())
        {
            return new GameOutcome(winner: null, GameTermination.InsufficientMaterial);
        }

        if (!MoveGeneration.HasLegalMove(Position))
        {
            if (IsInCheck())
            {
                var winner = Position.WhiteToMove ? PlayerColor.Black : PlayerColor.White;
                return new GameOutcome(winner, GameTermination.Checkmate);
            }

            return new GameOutcome(winner: null, GameTermination.Stalemate);
        }

        if (_moveExecutor.HasActiveNullMove)
        {
            return null;
        }
        if (Position.HalfmoveClock >= SeventyFiveMoveRuleHalfmoves)
        {
            return new GameOutcome(winner: null, GameTermination.SeventyFiveMoveRule);
        }
        if (CountRepetitions(FivefoldRepetitionCount) >= FivefoldRepetitionCount)
        {
            return new GameOutcome(winner: null, GameTermination.FivefoldRepetition);
        }

        return null;
    }

    /// <summary>
    /// Determines whether any position since the last capture, pawn move, or null move occurred at least twice.
    /// </summary>
    /// <returns><see langword="true"/> if two positions in that span are identical. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// The span runs from the position right after the last capture, pawn move, or null move up to the current position,
    /// both included, and is limited by the available history. Does not allocate.
    /// </remarks>
    public bool HasRepeatedPosition()
    {
        var newest = _currentPly - 1;
        var oldest = newest - RepetitionWindowPlies();

        for (var later = newest; later >= oldest + 2; later--)
        {
            var hash = _repetitionTable[later];
            for (var earlier = later - 2; earlier >= oldest; earlier -= 2)
            {
                if (_repetitionTable[earlier] == hash)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private int RepetitionWindowPlies()
    {
        var plies = Math.Min(Position.HalfmoveClock, _moveExecutor.PliesFromNull);
        return Math.Min(plies, _currentPly - 1);
    }

    private bool IsRepetition(int plyFromRoot)
    {
        var maxDistance = RepetitionWindowPlies();
        var previousMatches = 0;

        for (var distance = 2; distance <= maxDistance; distance += 2)
        {
            if (_repetitionTable[_currentPly - distance - 1] != Position.ZobristHash)
            {
                continue;
            }

            if (distance < plyFromRoot || ++previousMatches >= 2)
            {
                return true;
            }
        }

        return false;
    }

    private int CountRepetitions(int stopAfter)
    {
        var maxDistance = RepetitionWindowPlies();
        var occurrences = 1;

        for (var distance = 2; distance <= maxDistance; distance += 2)
        {
            if (_repetitionTable[_currentPly - distance - 1] != Position.ZobristHash)
            {
                continue;
            }

            occurrences++;
            if (occurrences >= stopAfter)
            {
                break;
            }
        }

        return occurrences;
    }

    private bool IsInsufficientMaterial()
    {
        if ((Position.WhitePawns | Position.BlackPawns
            | Position.WhiteRooks | Position.BlackRooks
            | Position.WhiteQueens | Position.BlackQueens).IsNotEmpty())
        {
            return false;
        }

        var bishops = Position.WhiteBishops | Position.BlackBishops;
        var knights = Position.WhiteKnights | Position.BlackKnights;
        if (knights.IsNotEmpty())
        {
            return bishops.IsEmpty() && knights.Count() == 1;
        }

        return AreOnOneSquareColor(bishops);
    }

    private static bool AreOnOneSquareColor(Bitboard bishops)
    {
        return (bishops & DarkSquares).IsEmpty() || (bishops & ~DarkSquares).IsEmpty();
    }
}
