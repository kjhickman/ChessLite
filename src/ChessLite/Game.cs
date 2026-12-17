using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using ChessLite.Parsing;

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

    private readonly GameHistory _history;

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
        _history = new GameHistory(GameHistory.DefaultCapacity);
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
        _history = new GameHistory(historyCapacity);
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
        _history = new GameHistory(GameHistory.DefaultCapacity);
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
        _history = new GameHistory(historyCapacity);
    }

    private Game(Position position, GameHistory history)
    {
        Position = position;
        _history = history;
    }

    /// <summary>
    /// Creates a deep copy of the current game, including position, move history, and repetition state.
    /// </summary>
    /// <returns>A new <see cref="Game"/> instance with identical state.</returns>
    public Game Clone()
    {
        return new Game(Position.Clone(), _history.Clone());
    }

    /// <summary>
    /// Gets the last move made and not yet undone.
    /// </summary>
    /// <value>
    /// The move as the game played it, or <see cref="Move.NullMove"/> when the last move was a null move
    /// or the game has no move to undo. Check <see cref="MoveCount"/> to tell the two apart.
    /// </value>
    /// <remarks>
    /// <see cref="MakeMove(Move)"/>, <see cref="TryMakeMove(Move)"/> and the UCI and SAN methods match their input
    /// to a legal move before they play it, and this property returns that legal move.
    /// <see cref="MoveDelta.From(Move)"/> gives its piece changes, and <see cref="MoveDelta.Reverse"/> of that delta
    /// gives the piece changes of <see cref="UndoMove()"/>.
    /// Search code that calls <see cref="MakeMoveUnchecked(Move)"/> already holds the move, and passing that move
    /// to <see cref="MoveDelta.From(Move)"/> is faster than reading it back here.
    /// </remarks>
    public Move LastMove => _history.LastMove;

    /// <summary>
    /// Gets the number of moves made and not yet undone, counting null moves.
    /// </summary>
    /// <value>
    /// The number of times <see cref="UndoMove()"/> can be called before it throws. Zero for a new game and after
    /// a reset.
    /// </value>
    public int MoveCount => _history.Count;

    /// <summary>
    /// Gets an enumerable collection of all moves made in the game. Ordered from first to last.
    /// </summary>
    /// <returns>An enumerable collection of moves from the game history.</returns>
    public IEnumerable<Move> GetMoveHistory()
    {
        return _history.GetMoves();
    }

    internal Move[] GetMoveArray() => _history.ToMoves();

    internal void CopyInitialPositionTo(Position destination)
    {
        destination.CopyFrom(Position);
        _history.Rewind(destination);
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

        return Position.TryGetLegalMove(move.From, move.To, move.PromotedPieceType, out legalMove);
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
        _history.MakeMove(Position, legalMove);
    }

    /// <summary>
    /// Makes a null move, passing the turn without moving a piece, when the current side is not in check.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the current side is in check.</exception>
    public void MakeNullMove()
    {
        if (Position.IsInCheck())
        {
            throw new InvalidOperationException("A null move cannot be made while the current side is in check.");
        }

        MakeNullMoveUnchecked();
    }

    /// <summary>
    /// Makes a trusted null move without checking whether the current side is in check.
    /// </summary>
    /// <remarks>
    /// This method is intended for search code that has already established that the current side is not in check.
    /// </remarks>
    public void MakeNullMoveUnchecked()
    {
        _history.MakeNullMove(Position);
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
        if (plyFromRoot < 0 || plyFromRoot > _history.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(plyFromRoot));
        }

        return _history.IsRepetition(Position, plyFromRoot);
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
        if (plyFromRoot < 0 || plyFromRoot > _history.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(plyFromRoot));
        }

        if (Position.HasInsufficientMaterial() || _history.IsRepetition(Position, plyFromRoot))
        {
            return true;
        }

        if (Position.HalfmoveClock < FiftyMoveRuleHalfmoves)
        {
            return false;
        }

        if (!Position.IsInCheck())
        {
            return true;
        }

        return MoveGeneration.HasLegalMove(Position);
    }

    /// <summary>
    /// Parses a move in UCI notation and applies it if it is legal.
    /// </summary>
    /// <param name="uciMove">The UCI move string.</param>
    /// <exception cref="FormatException">Thrown when <paramref name="uciMove"/> is malformed or not legal in the current position.</exception>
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
    /// <c>b1a1</c>, as <see cref="Position.TryParseUciMove(ReadOnlySpan{char}, bool, out Move)"/> describes.
    /// </param>
    /// <exception cref="FormatException">Thrown when <paramref name="uciMove"/> is malformed or not legal in the current position.</exception>
    public void MakeUciMove(ReadOnlySpan<char> uciMove, bool chess960)
    {
        if (!Position.TryParseUciMove(uciMove, chess960, out var legalMove))
        {
            ThrowInvalidUciMove(uciMove);
        }

        MakeMoveUnchecked(legalMove);
    }

    [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowInvalidUciMove(ReadOnlySpan<char> uciMove) =>
        throw new FormatException($"UCI move '{uciMove}' is malformed or not legal in the current position.");

    /// <summary>
    /// Parses a move in SAN notation and applies it if it is legal.
    /// </summary>
    /// <param name="sanMove">The SAN move string.</param>
    /// <exception cref="FormatException">
    /// Thrown when <paramref name="sanMove"/> is malformed or matches no legal move, or more than one, in the current
    /// position. The message says which.
    /// </exception>
    public void MakeSanMove(ReadOnlySpan<char> sanMove)
    {
        var move = SanParser.MatchMove(Position, sanMove);
        MakeMoveUnchecked(move);
    }

    /// <summary>
    /// Undoes the last move made on the board and restores the previous position.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when there are no moves to undo.</exception>
    public void UndoMove()
    {
        _history.UndoMove(Position);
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

    /// <summary>
    /// Resets the game to the position a FEN string describes, clearing the move history and repetition table.
    /// </summary>
    /// <param name="fen">The FEN string, read as <see cref="Fen.TryParseBuilder"/> describes.</param>
    /// <returns>
    /// <see langword="true"/> if the FEN describes a position <see cref="Fen.TryParse"/> accepts and the game was reset.
    /// Otherwise, <see langword="false"/>, and the game is unchanged.
    /// </returns>
    /// <remarks>
    /// Writes the new position into the game's existing <see cref="Position"/> instead of creating one, so an engine
    /// can handle each UCI <c>position fen</c> command without allocating. It allocates only when a side that may castle
    /// has its king or a castling rook off the standard square, as in Chess960, or when the side to move has enough
    /// promoted pieces that its legal moves must be counted against <see cref="Move.MaxLegalMoves"/>.
    /// </remarks>
    public bool TryResetPosition(ReadOnlySpan<char> fen)
    {
        if (!FenParser.TryParseSetup(fen, out var setup, out _) || !setup.TryInitialize(Position))
        {
            return false;
        }

        _history.Clear();
        return true;
    }

    internal void ResetPositionOwned(Position position)
    {
        Position = position;
        _history.Clear();
    }

    internal void ResetPositionCopiedFrom(Position source)
    {
        Position.CopyFrom(source);
        _history.Clear();
    }

    /// <summary>
    /// Gets the number of occurrences of the current position in the available repetition history.
    /// The current position is included in the count, and null moves create a history boundary.
    /// </summary>
    /// <returns>The number of occurrences of the current position.</returns>
    public int GetRepetitionCount()
    {
        return _history.CountRepetitions(Position, int.MaxValue);
    }

    /// <summary>
    /// Gets the draw claims currently available to the side to move.
    /// Claimable draws do not automatically end the game.
    /// </summary>
    /// <returns>The available draw claims, or <see cref="DrawClaim.None"/>.</returns>
    public DrawClaim GetCurrentDrawClaims()
    {
        if (_history.HasActiveNullMove
            || Position.HalfmoveClock >= SeventyFiveMoveRuleHalfmoves
            || Position.HasInsufficientMaterial())
        {
            return DrawClaim.None;
        }

        var repetitionCount = _history.CountRepetitions(Position, FivefoldRepetitionCount);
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

        if (_history.HasActiveNullMove
            || Position.HalfmoveClock >= SeventyFiveMoveRuleHalfmoves
            || Position.HasInsufficientMaterial()
            || _history.CountRepetitions(Position, FivefoldRepetitionCount) >= FivefoldRepetitionCount)
        {
            return DrawClaim.None;
        }

        MakeMoveUnchecked(legalMove);
        try
        {
            var claims = DrawClaim.None;
            if (_history.CountRepetitions(Position, ThreefoldRepetitionCount) >= ThreefoldRepetitionCount)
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
        if (Position.HasInsufficientMaterial())
        {
            return new GameOutcome(winner: null, GameTermination.InsufficientMaterial);
        }

        if (!MoveGeneration.HasLegalMove(Position, out var inCheck))
        {
            if (inCheck)
            {
                return new GameOutcome(Position.SideToMove.Opponent(), GameTermination.Checkmate);
            }

            return new GameOutcome(winner: null, GameTermination.Stalemate);
        }

        if (_history.HasActiveNullMove)
        {
            return null;
        }
        if (Position.HalfmoveClock >= SeventyFiveMoveRuleHalfmoves)
        {
            return new GameOutcome(winner: null, GameTermination.SeventyFiveMoveRule);
        }
        if (_history.CountRepetitions(Position, FivefoldRepetitionCount) >= FivefoldRepetitionCount)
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
        return _history.HasRepeatedPosition(Position);
    }

    internal void ResetToRepetitionWindowOf(Game source)
    {
        Position.CopyFrom(source.Position);
        _history.CopyRepetitionWindowFrom(source._history, source.Position);
    }
}
