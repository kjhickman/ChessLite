using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;
using ChessLite.Syzygy;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(invocationCount: 5_000)]
public class SyzygyRootProbeBenchmarks
{
    private const int GameCount = 8;

    private static readonly string[] RootPositions =
    [
        "4k3/8/8/8/8/8/4P3/4K3 w - - 0 1",
        "4k3/4p3/8/8/8/8/8/4K3 b - - 0 1",
        "4k3/8/4K3/8/4P3/8/8/8 w - - 98 60",
        "8/4P3/8/8/8/8/k7/4K3 w - - 0 1",
        "8/8/8/8/8/8/1k6/3QK3 w - - 0 1",
        "8/8/8/8/8/8/1k6/3QK3 b - - 0 1",
        "8/8/8/3k4/8/8/8/R3K3 w - - 0 1",
        "r3k3/8/8/8/3K4/8/8/8 w - - 0 1",
    ];

    private readonly SyzygyRootMove[] _rootMoves = new SyzygyRootMove[SyzygyTablebases.MaxRootMoves];
    private SyzygyTablebases _tables = null!;
    private Game[] _games = null!;

    [GlobalSetup]
    public void Setup()
    {
        _tables = SyzygyTablebases.Load(Path.Combine(AppContext.BaseDirectory, "TestData", "Syzygy"));
        _games = RootPositions.Select(fen => new Game(Fen.Parse(fen))).ToArray();
        if (_games.Length != GameCount)
        {
            throw new InvalidOperationException($"Expected {GameCount} games, found {_games.Length}.");
        }

        foreach (var game in _games)
        {
            if (!_tables.TryProbeRoot(game, useRule50: true, _rootMoves, out _, out var tables) || tables != SyzygyRootTables.Dtz)
            {
                throw new InvalidOperationException($"No Syzygy DTZ table ranks the moves of {Fen.Format(game)}.");
            }
        }
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _tables.Dispose();
    }

    [Benchmark(OperationsPerInvoke = GameCount)]
    public int TryProbeRoot()
    {
        var rankedMoves = 0;
        foreach (var game in _games)
        {
            _tables.TryProbeRoot(game, useRule50: true, _rootMoves, out var count, out _);
            rankedMoves += count;
        }

        return rankedMoves;
    }
}
