using ChessLite;
using ChessLite.Movement;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Syzygy;

/// <summary>
/// Reads Syzygy endgame tablebases: WDL (<c>.rtbw</c>) and DTZ (<c>.rtbz</c>) files of up to seven pieces.
/// </summary>
/// <remarks>
/// Tables are memory-mapped and opened lazily on their first probe. A mapped table keeps no file handle open.
/// One instance can be shared and probed from many threads at once. Every probe only reads the position or game it is given, so threads can probe the same
/// object at once, but nothing may modify it during a call. Do not call <see cref="Dispose"/> while a probe is
/// running. A probe never covers a position with castling rights, with more pieces than <see cref="MaxPieces"/>,
/// or with the side not to move in check.
/// </remarks>
public sealed class SyzygyTablebases : IDisposable
{
    /// <summary>
    /// The number of root moves <see cref="TryProbeRoot"/> can write, equal to the maximum number of legal moves in any position.
    /// </summary>
    public const int MaxRootMoves = MoveGeneration.MaxLegalMoves;

    private const string NoPath = "<empty>";
    private const string WdlSuffix = ".rtbw";
    private const string DtzSuffix = ".rtbz";
    private const int CompleteFileSizeRemainder = 16;
    private const int NoCapture = -3;
    private const int CertainWinRank = 100_000;
    private const int WinRankUnderRule50 = CertainWinRank - 100;

    [ThreadStatic]
    private static Game? _scratchGame;

    private readonly Dictionary<ulong, SyzygyTableSet> _tables = [];
    private readonly List<SyzygyTableSet> _tableSets = [];
    private bool _disposed;

    private SyzygyTablebases(string[] directories, TimeProvider clock)
    {
        foreach (var material in SyzygyMaterial.AllTables())
        {
            if (FindCompleteFile(directories, material.Name + WdlSuffix) is not { } wdlPath)
            {
                continue;
            }

            var tables = new SyzygyTableSet(material, wdlPath, FindCompleteFile(directories, material.Name + DtzSuffix), clock);
            _tableSets.Add(tables);
            _tables[material.Key] = tables;
            _tables[material.MirroredKey] = tables;
            MaxPieces = Math.Max(MaxPieces, material.PieceCount);
            DtzTableCount += tables.HasDtz ? 1 : 0;
        }
    }

    private enum ProbeState
    {
        ChangeSideToMove = -1,
        Failed = 0,
        Ok = 1,
        ZeroingBestMove = 2,
    }

    /// <summary>
    /// Gets the piece count of the largest loaded WDL table, or zero when no table was found.
    /// </summary>
    public int MaxPieces { get; }

    internal int WdlTableCount => _tableSets.Count;

    internal int DtzTableCount { get; }

    private static ReadOnlySpan<sbyte> DtzBeforeZeroing => [-1, -101, 0, 101, 1];

    /// <summary>
    /// Finds the Syzygy tables in the specified directories.
    /// </summary>
    /// <remarks>
    /// For each table the first directory that holds its file wins, and the table is skipped when that file's size
    /// is not a complete Syzygy file. A missing directory holds no tables. Files are not opened until a probe needs
    /// them, so a corrupt table makes those probes fail rather than this method. A corrupt table is not read again.
    /// A table that an I/O error kept from opening reads as missing for one second, and the next probe that needs it
    /// after that opens it again.
    /// </remarks>
    /// <param name="syzygyPath">
    /// The directories to search, separated by <see cref="Path.PathSeparator"/>. <see langword="null"/>, an empty or
    /// whitespace string, or <c>&lt;empty&gt;</c> loads no tables.
    /// </param>
    /// <returns>The tablebases found, possibly none.</returns>
    public static SyzygyTablebases Load(string? syzygyPath) => Load(syzygyPath, TimeProvider.System);

    internal static SyzygyTablebases Load(string? syzygyPath, TimeProvider clock)
    {
        var directories = string.IsNullOrWhiteSpace(syzygyPath) || syzygyPath == NoPath
            ? []
            : syzygyPath.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new SyzygyTablebases(directories, clock);
    }

    /// <summary>
    /// Probes the WDL tables for a position.
    /// </summary>
    /// <remarks>The result ignores the halfmove clock.</remarks>
    /// <param name="position">The position to probe.</param>
    /// <param name="wdl">
    /// When this method returns <see langword="true"/>, the result for the side to move. Otherwise <see cref="SyzygyWdl.Draw"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the tables resolved the position. <see langword="false"/> if the position has castling
    /// rights, more pieces than <see cref="MaxPieces"/>, or the side not to move in check, or if a table it needs,
    /// including one reached through a capture, is missing or unreadable.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="position"/> is <see langword="null"/>.</exception>
    public bool TryProbeWdl(Position position, out SyzygyWdl wdl)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(position);
        wdl = SyzygyWdl.Draw;
        if (!Covers(position))
        {
            return false;
        }

        var state = ProbeState.Ok;
        var value = ProbeWdl(ScratchGameAt(position), ref state);
        if (state == ProbeState.Failed)
        {
            return false;
        }

        wdl = (SyzygyWdl)value;
        return true;
    }

    /// <summary>
    /// Probes the DTZ tables for the distance to zeroing of a position.
    /// </summary>
    /// <remarks>
    /// The distance counts plies to the next capture or pawn move with best play, positive when the side to move
    /// wins, negative when it loses, and zero for a draw. A cursed win or blessed loss adds 100 to the magnitude.
    /// As with Syzygy DTZ in general, the value can be one ply above the exact distance. The result ignores the
    /// halfmove clock.
    /// </remarks>
    /// <param name="position">The position to probe.</param>
    /// <param name="dtz">When this method returns <see langword="true"/>, the distance to zeroing. Otherwise zero.</param>
    /// <returns>
    /// <see langword="true"/> if the tables resolved the position. <see langword="false"/> if the position has castling
    /// rights, more pieces than <see cref="MaxPieces"/>, or the side not to move in check, or if a WDL or DTZ table it
    /// needs is missing or unreadable.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="position"/> is <see langword="null"/>.</exception>
    public bool TryProbeDtz(Position position, out int dtz)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(position);
        dtz = 0;
        if (!Covers(position))
        {
            return false;
        }

        var state = ProbeState.Ok;
        var value = ProbeDtz(ScratchGameAt(position), ref state);
        if (state == ProbeState.Failed)
        {
            return false;
        }

        dtz = value;
        return true;
    }

    /// <summary>
    /// Ranks every legal move of the current position of a game by its tablebase result.
    /// </summary>
    /// <remarks>
    /// The moves are ranked by DTZ tables when they resolve every move, and by WDL tables otherwise. Moves are written
    /// in legal move generation order, not sorted by rank. See <see cref="SyzygyRootMove"/> for how ranks order moves.
    /// A move that repeats a position in the game's history counts as a draw. When a position has already repeated
    /// since the last capture or pawn move, as <see cref="Game.HasRepeatedPosition"/> reports, DTZ ranking ranks no
    /// win as certain under the fifty-move rule. WDL ranking ignores earlier repetitions.
    /// </remarks>
    /// <param name="game">The game whose current position to rank. Its history is used to detect repetitions.</param>
    /// <param name="useRule50">
    /// Whether the fifty-move rule decides each move's <see cref="SyzygyRootMove.Wdl"/>. When <see langword="false"/>,
    /// a cursed win counts as a win and a blessed loss as a loss.
    /// </param>
    /// <param name="rootMoves">The span to write the ranked moves to. Must hold at least <see cref="MaxRootMoves"/> moves.</param>
    /// <param name="rootMoveCount">
    /// When this method returns <see langword="true"/>, the number of moves written to <paramref name="rootMoves"/>. Otherwise zero.
    /// </param>
    /// <param name="tables">
    /// When this method returns <see langword="true"/>, the tables that ranked the moves. Otherwise <see cref="SyzygyRootTables.None"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the moves were ranked. <see langword="false"/> if the position has castling rights, more
    /// pieces than <see cref="MaxPieces"/>, the side not to move in check, or no legal moves, or if a WDL table it needs
    /// is missing or unreadable.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="game"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="rootMoves"/> holds fewer than <see cref="MaxRootMoves"/> moves.</exception>
    public bool TryProbeRoot(Game game, bool useRule50, Span<SyzygyRootMove> rootMoves, out int rootMoveCount, out SyzygyRootTables tables)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(game);
        if (rootMoves.Length < MaxRootMoves)
        {
            throw new ArgumentException($"The span must hold at least {MaxRootMoves} moves.", nameof(rootMoves));
        }

        rootMoveCount = 0;
        tables = SyzygyRootTables.None;
        if (!Covers(game.Position))
        {
            return false;
        }

        var probeGame = game.Clone();
        Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var moveCount = probeGame.WriteLegalMoves(moves);
        if (moveCount == 0)
        {
            return false;
        }

        moves = moves[..moveCount];
        tables = TryRankByDtz(probeGame, moves, game.HasRepeatedPosition(), useRule50, rootMoves) ? SyzygyRootTables.Dtz
            : TryRankByWdl(probeGame, moves, useRule50, rootMoves) ? SyzygyRootTables.Wdl
            : SyzygyRootTables.None;
        if (tables == SyzygyRootTables.None)
        {
            return false;
        }

        rootMoveCount = moveCount;
        return true;
    }

    /// <summary>
    /// Unmaps every table this instance opened. Probes after this call throw <see cref="ObjectDisposedException"/>.
    /// Do not call while a probe is running.
    /// </summary>
    public void Dispose()
    {
        _disposed = true;
        foreach (var tables in _tableSets)
        {
            tables.Dispose();
        }
    }

    private static Game ScratchGameAt(Position position)
    {
        var game = _scratchGame ??= new Game();
        game.ResetPositionCopiedFrom(position);
        return game;
    }

    private static string? FindCompleteFile(string[] directories, string fileName)
    {
        foreach (var directory in directories)
        {
            var file = new FileInfo(Path.Combine(directory, fileName));
            if (file.Exists)
            {
                return (file.Length & 63) == CompleteFileSizeRemainder ? file.FullName : null;
            }
        }

        return null;
    }

    private bool Covers(Position position)
    {
        return position.CastlingRights == CastlingRights.None
            && position.AllPieces.Count() <= MaxPieces
            && !SideNotToMoveIsInCheck(position);
    }

    private static bool SideNotToMoveIsInCheck(Position position)
    {
        var king = position.WhiteToMove ? position.BlackKing : position.WhiteKing;
        return AttackGeneration.IsSquareAttacked(position, king.GetFirstSquare(), byWhite: position.WhiteToMove);
    }

    private bool TryRankByDtz(Game game, ReadOnlySpan<Move> moves, bool hasRepeated, bool useRule50, Span<SyzygyRootMove> rootMoves)
    {
        var halfmoveClock = game.Position.HalfmoveClock;
        for (var i = 0; i < moves.Length; i++)
        {
            var state = ProbeState.Ok;
            int dtz;
            game.MakeMoveUnchecked(moves[i]);
            if (game.Position.HalfmoveClock == 0)
            {
                dtz = DtzBeforeZeroing[-ProbeWdl(game, ref state) + 2];
            }
            else if (game.IsSearchRepetition(1))
            {
                dtz = 0;
            }
            else
            {
                dtz = -ProbeDtz(game, ref state);
                dtz += Math.Sign(dtz);
            }

            if (dtz == 2 && IsMate(game))
            {
                dtz = 1;
            }

            game.UndoMove();
            if (state == ProbeState.Failed)
            {
                return false;
            }

            var rank = Rank(dtz, halfmoveClock, hasRepeated);
            rootMoves[i] = new SyzygyRootMove(moves[i], Classify(rank, useRule50), dtz, rank);
        }

        return true;
    }

    private bool TryRankByWdl(Game game, ReadOnlySpan<Move> moves, bool useRule50, Span<SyzygyRootMove> rootMoves)
    {
        for (var i = 0; i < moves.Length; i++)
        {
            var state = ProbeState.Ok;
            game.MakeMoveUnchecked(moves[i]);
            var isRuleDraw = useRule50 ? game.IsSearchDraw(1) : game.IsSearchRepetition(1);
            var wdl = isRuleDraw ? 0 : -ProbeWdl(game, ref state);
            game.UndoMove();
            if (state == ProbeState.Failed)
            {
                return false;
            }

            var rank = Rank(DtzBeforeZeroing[wdl + 2], halfmoveClock: 0, hasRepeated: false);
            rootMoves[i] = new SyzygyRootMove(moves[i], Classify(rank, useRule50), Dtz: null, rank);
        }

        return true;
    }

    private static int Rank(int dtz, int halfmoveClock, bool hasRepeated)
    {
        if (dtz > 0)
        {
            return dtz + halfmoveClock <= 99 && !hasRepeated ? CertainWinRank : CertainWinRank - (dtz + halfmoveClock);
        }

        if (dtz < 0)
        {
            return -dtz * 2 + halfmoveClock < 100 ? -CertainWinRank : -CertainWinRank + (-dtz + halfmoveClock);
        }

        return 0;
    }

    private static SyzygyWdl Classify(int rank, bool useRule50)
    {
        var winRank = useRule50 ? WinRankUnderRule50 : 1;
        return rank >= winRank ? SyzygyWdl.Win
            : rank > 0 ? SyzygyWdl.CursedWin
            : rank == 0 ? SyzygyWdl.Draw
            : rank > -winRank ? SyzygyWdl.BlessedLoss
            : SyzygyWdl.Loss;
    }

    private int ProbeDtz(Game game, ref ProbeState state)
    {
        var wdl = ProbeWdl(game, ref state);
        if (state == ProbeState.Failed || wdl == 0)
        {
            return 0;
        }

        if (state == ProbeState.ZeroingBestMove)
        {
            return DtzBeforeZeroing[wdl + 2];
        }

        Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var moveCount = 0;
        if (wdl > 0)
        {
            moveCount = game.WriteLegalMoves(moves);
            for (var i = 0; i < moveCount; i++)
            {
                var move = moves[i];
                if (!IsPawnMove(move) || move.IsCapture)
                {
                    continue;
                }

                game.MakeMoveUnchecked(move);
                var value = -ProbeWdl(game, ref state);
                game.UndoMove();
                if (state == ProbeState.Failed)
                {
                    return 0;
                }

                if (value == wdl)
                {
                    return DtzBeforeZeroing[wdl + 2];
                }
            }
        }

        var dtz = ProbeDtzTable(game.Position, wdl, ref state);
        if (state != ProbeState.ChangeSideToMove)
        {
            return DtzBeforeZeroing[wdl + 2] + (wdl > 0 ? dtz : -dtz);
        }

        int best;
        if (wdl > 0)
        {
            best = int.MaxValue;
        }
        else
        {
            best = DtzBeforeZeroing[wdl + 2];
            moveCount = game.WriteLegalMoves(moves);
        }

        for (var i = 0; i < moveCount; i++)
        {
            var move = moves[i];
            if (move.IsCapture || IsPawnMove(move))
            {
                continue;
            }

            game.MakeMoveUnchecked(move);
            var value = -ProbeDtz(game, ref state);
            var mates = value == 1 && IsMate(game);
            game.UndoMove();
            if (mates)
            {
                best = 1;
            }
            else if (wdl > 0)
            {
                if (value > 0 && value + 1 < best)
                {
                    best = value + 1;
                }
            }
            else if (value - 1 < best)
            {
                best = value - 1;
            }

            if (state == ProbeState.Failed)
            {
                return 0;
            }
        }

        return best;
    }

    private int ProbeWdl(Game game, ref ProbeState state)
    {
        state = ProbeState.Ok;
        Span<Move> captures = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var captureCount = game.WriteLegalCaptures(captures);
        var bestCapture = NoCapture;
        var bestEnPassant = NoCapture;

        for (var i = 0; i < captureCount; i++)
        {
            var capture = captures[i];
            game.MakeMoveUnchecked(capture);
            var value = -ProbeCaptures(game, -2, -bestCapture, ref state);
            game.UndoMove();
            if (state == ProbeState.Failed)
            {
                return 0;
            }

            if (value <= bestCapture)
            {
                continue;
            }

            if (value == 2)
            {
                state = ProbeState.ZeroingBestMove;
                return 2;
            }

            if (capture.SpecialMoveType != SpecialMoveType.EnPassant)
            {
                bestCapture = value;
            }
            else if (value > bestEnPassant)
            {
                bestEnPassant = value;
            }
        }

        var tableValue = ProbeWdlTable(game.Position, ref state);
        if (state == ProbeState.Failed)
        {
            return 0;
        }

        if (bestEnPassant > bestCapture)
        {
            if (bestEnPassant > tableValue)
            {
                state = ProbeState.ZeroingBestMove;
                return bestEnPassant;
            }

            bestCapture = bestEnPassant;
        }

        if (bestCapture >= tableValue)
        {
            state = bestCapture > 0 ? ProbeState.ZeroingBestMove : ProbeState.Ok;
            return bestCapture;
        }

        if (bestEnPassant > NoCapture && tableValue == 0 && !game.IsInCheck() && OnlyEnPassantIsLegal(game))
        {
            state = ProbeState.ZeroingBestMove;
            return bestEnPassant;
        }

        return tableValue;
    }

    private int ProbeCaptures(Game game, int alpha, int beta, ref ProbeState state)
    {
        Span<Move> captures = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var captureCount = game.WriteLegalCaptures(captures);
        for (var i = 0; i < captureCount; i++)
        {
            game.MakeMoveUnchecked(captures[i]);
            var value = -ProbeCaptures(game, -beta, -alpha, ref state);
            game.UndoMove();
            if (state == ProbeState.Failed)
            {
                return 0;
            }

            if (value > alpha)
            {
                if (value >= beta)
                {
                    return value;
                }

                alpha = value;
            }
        }

        var tableValue = ProbeWdlTable(game.Position, ref state);
        return Math.Max(alpha, tableValue);
    }

    private int ProbeWdlTable(Position position, ref ProbeState state)
    {
        var key = SyzygyMaterial.KeyOf(position);
        if (key == 0)
        {
            return 0;
        }

        if (_tables.TryGetValue(key, out var tables) && tables.Wdl is { } table && table.TryProbe(position, key, out var wdl))
        {
            return wdl;
        }

        state = ProbeState.Failed;
        return 0;
    }

    private int ProbeDtzTable(Position position, int wdl, ref ProbeState state)
    {
        var key = SyzygyMaterial.KeyOf(position);
        if (!_tables.TryGetValue(key, out var tables) || tables.Dtz is not { } table)
        {
            state = ProbeState.Failed;
            return 0;
        }

        var lookup = table.Probe(position, key, wdl, out var dtz);
        if (lookup != DtzLookup.Found)
        {
            state = lookup == DtzLookup.OtherSideToMove ? ProbeState.ChangeSideToMove : ProbeState.Failed;
        }

        return dtz;
    }

    private static bool OnlyEnPassantIsLegal(Game game)
    {
        Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var moveCount = game.WriteLegalMoves(moves);
        for (var i = 0; i < moveCount; i++)
        {
            if (moves[i].SpecialMoveType != SpecialMoveType.EnPassant)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsMate(Game game) => game.IsInCheck() && !game.HasAnyLegalMove();

    private static bool IsPawnMove(Move move) => move.PieceType is PieceType.WhitePawn or PieceType.BlackPawn;
}
