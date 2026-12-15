using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;
using ChessLite.State;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class FenWritingBenchmarks
{
    public static IEnumerable<FenScenario> FenScenarios =>
    [
        new FenScenario(
            "StartingPosition",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"),
        new FenScenario(
            "ComplexMiddlegame",
            "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1"),
        new FenScenario(
            "SimpleEndgame",
            "8/8/1k6/6N1/1pp3P1/1P3K1p/8/8 w - - 0 9"),
    ];

    [ParamsSource(nameof(FenScenarios))]
    public FenScenario Scenario { get; set; } = null!;

    public Position Position { get; set; } = null!;

    [GlobalSetup]
    public void Setup()
    {
        Position = Fen.Parse(Scenario.Fen);
    }

    [Benchmark]
    public string WriteFen()
    {
        return Fen.Format(Position);
    }
}
