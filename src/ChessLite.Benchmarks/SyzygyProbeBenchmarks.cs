using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;
using ChessLite.Syzygy;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(invocationCount: 100_000)]
public class SyzygyProbeBenchmarks
{
    private const int PositionCount = 16;

    private static readonly string[] DecompressingPositions =
    [
        "4k3/8/8/8/8/8/4P3/4K3 w - - 0 1",
        "4k3/8/8/8/8/8/4P3/4K3 b - - 0 1",
        "4k3/4p3/8/8/8/8/8/4K3 b - - 0 1",
        "4k3/4p3/8/8/8/8/8/4K3 w - - 0 1",
        "8/8/3k4/8/8/1P6/8/2K5 w - - 0 1",
        "8/8/3k4/8/8/1P6/8/2K5 b - - 0 1",
        "2k5/8/1p6/8/8/3K4/8/8 b - - 0 1",
        "2k5/8/1p6/8/8/3K4/8/8 w - - 0 1",
        "8/8/8/8/8/8/1k6/3QK3 b - - 0 1",
        "3qk3/1K6/8/8/8/8/8/8 w - - 0 1",
        "8/8/8/3k4/8/8/8/Q3K3 b - - 0 1",
        "q3k3/8/8/8/3K4/8/8/8 w - - 0 1",
        "8/8/8/3k4/8/8/8/R3K3 b - - 0 1",
        "r3k3/8/8/8/3K4/8/8/8 w - - 0 1",
        "8/8/8/8/8/2k5/8/5RK1 b - - 0 1",
        "5rk1/8/2K5/8/8/8/8/8 w - - 0 1",
    ];

    private SyzygyTablebases _tables = null!;
    private Game[] _games = null!;

    [GlobalSetup]
    public void Setup()
    {
        _tables = SyzygyTablebases.Load(Path.Combine(AppContext.BaseDirectory, "TestData", "Syzygy"));
        _games = DecompressingPositions.Select(fen => new Game(Fen.Parse(fen))).ToArray();
        if (_games.Length != PositionCount)
        {
            throw new InvalidOperationException($"Expected {PositionCount} positions, found {_games.Length}.");
        }

        foreach (var game in _games)
        {
            if (!_tables.TryProbeWdl(game, out _))
            {
                throw new InvalidOperationException($"No Syzygy table covers {Fen.Format(game)}.");
            }
        }
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _tables.Dispose();
    }

    [Benchmark(OperationsPerInvoke = PositionCount)]
    public int TryProbeWdl()
    {
        var sum = 0;
        foreach (var game in _games)
        {
            _tables.TryProbeWdl(game, out var wdl);
            sum += (int)wdl;
        }

        return sum;
    }
}
