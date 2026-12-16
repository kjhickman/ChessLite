using BenchmarkDotNet.Attributes;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class GameResetBenchmarks
{
    public static IEnumerable<GameResetScenario> ResetScenarios =>
    [
        new GameResetScenario(
            "ComplexMiddlegame",
            "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1",
            Succeeds: true),
        new GameResetScenario(
            "MalformedRank",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPP/RNBQKBNR w KQkq - 0 1",
            Succeeds: false),
    ];

    private readonly Game _game = new();

    [ParamsSource(nameof(ResetScenarios))]
    public GameResetScenario Scenario { get; set; } = null!;

    [GlobalSetup]
    public void Setup()
    {
        if (_game.TryResetPosition(Scenario.Fen) != Scenario.Succeeds)
        {
            throw new InvalidOperationException($"{Scenario.Label}: TryResetPosition should return {Scenario.Succeeds}.");
        }
    }

    [Benchmark]
    public bool ResetGame() => _game.TryResetPosition(Scenario.Fen);

    public sealed record GameResetScenario(string Label, string Fen, bool Succeeds) : Scenario(Label);
}
