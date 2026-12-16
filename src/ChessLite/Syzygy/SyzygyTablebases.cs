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
/// One instance can be shared and probed from many threads at once. Every probe only reads the position or game
/// it is given, so threads can probe the same object at once, but nothing may modify it during a call. Do not call
/// <see cref="Dispose"/> while a probe is running. A probe never covers a position with castling rights, with more
/// pieces than <see cref="MaxPieces"/>, or with the side not to move in check.
/// </remarks>
public sealed class SyzygyTablebases : IDisposable
{
    /// <summary>
    /// The number of root moves <see cref="TryProbeRoot"/> can write, equal to the maximum number of legal moves in any position.
    /// </summary>
    public const int MaxRootMoves = Move.MaxLegalMoves;

    private const string NoPath = "<empty>";
    private const string WdlSuffix = ".rtbw";
    private const string DtzSuffix = ".rtbz";
    private const int FileSizeAlignment = 64;
    private const int CompleteFileSizeRemainder = 16;

    [ThreadStatic]
    private static Game? _scratchGame;

    private readonly List<SyzygyTableSet> _tableSets = [];
    private readonly SyzygySearch _search;
    private bool _disposed;

    private SyzygyTablebases(string[] directoryPaths, TimeProvider clock)
    {
        var directories = Array.ConvertAll(directoryPaths, path => new SyzygyDirectory(path));
        var tablesByKey = new Dictionary<ulong, SyzygyTableSet>();
        foreach (var material in SyzygyMaterial.AllTables())
        {
            if (FindCompleteFile(directories, material.Name, WdlSuffix) is not { } wdlPath)
            {
                continue;
            }

            var tables = new SyzygyTableSet(material, wdlPath, FindCompleteFile(directories, material.Name, DtzSuffix), clock);
            _tableSets.Add(tables);
            tablesByKey[material.Key] = tables;
            tablesByKey[material.MirroredKey] = tables;
            MaxPieces = Math.Max(MaxPieces, material.PieceCount);
            DtzTableCount += tables.HasDtz ? 1 : 0;
        }

        _search = new SyzygySearch(tablesByKey);
    }

    /// <summary>
    /// Gets the piece count of the largest loaded WDL table, or zero when no table was found.
    /// </summary>
    public int MaxPieces { get; }

    internal int WdlTableCount => _tableSets.Count;

    internal int DtzTableCount { get; }

    /// <summary>
    /// Finds the Syzygy tables in the specified directories.
    /// </summary>
    /// <remarks>
    /// For each table the first directory that holds its file wins, and the table is skipped when that file's size
    /// is not a complete Syzygy file. A missing directory holds no tables. Files are not opened until a probe needs
    /// them, so a corrupt table makes those probes fail rather than this method. A table that fails to open because
    /// its data is corrupt or access to it is denied stays missing for the life of this instance. A table that an I/O
    /// error kept from opening reads as missing for one second, and the next probe that needs it after that tries to
    /// open it again.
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
        if (!Covers(position) || !_search.TryProbeWdl(ScratchGameAt(position), out var value))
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
        return Covers(position) && _search.TryProbeDtz(ScratchGameAt(position), out dtz);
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

        var probeGame = ScratchGameAt(game);
        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        var moveCount = probeGame.Position.WriteLegalMoves(moves);
        if (moveCount == 0)
        {
            return false;
        }

        moves = moves[..moveCount];
        tables = SyzygyRootRanking.TryRankByDtz(_search, probeGame, moves, game.HasRepeatedPosition(), useRule50, rootMoves) ? SyzygyRootTables.Dtz
            : SyzygyRootRanking.TryRankByWdl(_search, probeGame, moves, useRule50, rootMoves) ? SyzygyRootTables.Wdl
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

    private static Game ScratchGameAt(Game source)
    {
        var game = _scratchGame ??= new Game();
        game.ResetToRepetitionWindowOf(source);
        return game;
    }

    private static string? FindCompleteFile(SyzygyDirectory[] directories, string tableName, string suffix)
    {
        Span<char> fileName = stackalloc char[tableName.Length + suffix.Length];
        tableName.CopyTo(fileName);
        suffix.CopyTo(fileName[tableName.Length..]);
        foreach (var directory in directories)
        {
            if (directory.TryFind(fileName, out var fullName, out var length))
            {
                return length % FileSizeAlignment == CompleteFileSizeRemainder ? fullName : null;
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
        var mover = position.SideToMove;
        return AttackGeneration.IsSquareAttacked(position, position.KingSquare(mover.Opponent()), mover);
    }
}
