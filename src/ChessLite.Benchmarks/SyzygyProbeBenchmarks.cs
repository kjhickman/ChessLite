using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;
using ChessLite.Syzygy;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class SyzygyProbeBenchmarks
{
    private const int PositionCount = 16;

    private const int UncoveredPlyStep = 5;

    private const int MostPiecesAnySyzygyTableHas = 7;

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
    private Position[] _positions = null!;
    private Position[] _uncoveredPositions = null!;

    [GlobalSetup]
    public void Setup()
    {
        _tables = SyzygyTablebases.Load(Path.Combine(AppContext.BaseDirectory, "TestData", "Syzygy"));
        _positions = DecompressingPositions.Select(fen => Fen.Parse(fen)).ToArray();
        if (_positions.Length != PositionCount)
        {
            throw new InvalidOperationException($"Expected {PositionCount} positions, found {_positions.Length}.");
        }

        foreach (var position in _positions)
        {
            if (!_tables.TryProbeWdl(position, out _) || !_tables.TryProbeDtz(position, out _))
            {
                throw new InvalidOperationException($"No Syzygy table covers {Fen.Format(position)}.");
            }
        }

        var game = new Game();
        _uncoveredPositions = new Position[PositionCount];
        for (var ply = 0; ply < PositionCount * UncoveredPlyStep; ply++)
        {
            if (ply % UncoveredPlyStep == 0)
            {
                _uncoveredPositions[ply / UncoveredPlyStep] = game.Position.Clone();
            }

            game.MakeUciMove(SampleGames.LongGame[ply]);
        }

        foreach (var position in _uncoveredPositions)
        {
            var beyondAnyTable = position.CastlingRights != CastlingRights.None
                || position.AllPieces.Count() > MostPiecesAnySyzygyTableHas;
            if (!beyondAnyTable || _tables.TryProbeWdl(position, out _))
            {
                throw new InvalidOperationException($"A Syzygy table could cover {Fen.Format(position)}.");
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
        foreach (var position in _positions)
        {
            _tables.TryProbeWdl(position, out var wdl);
            sum += (int)wdl;
        }

        return sum;
    }

    [Benchmark(OperationsPerInvoke = PositionCount)]
    public int TryProbeDtz()
    {
        var sum = 0;
        foreach (var position in _positions)
        {
            _tables.TryProbeDtz(position, out var dtz);
            sum += dtz;
        }

        return sum;
    }

    [Benchmark(OperationsPerInvoke = PositionCount)]
    public int TryProbeWdlUncovered()
    {
        var covered = 0;
        foreach (var position in _uncoveredPositions)
        {
            if (_tables.TryProbeWdl(position, out _))
            {
                covered++;
            }
        }

        return covered;
    }
}
