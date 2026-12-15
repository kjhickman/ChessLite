using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class UciWritingBenchmarks
{
    public static IEnumerable<UciWriteScenario> UciWriteScenarios =>
    [
        new UciWriteScenario(
            "QuietMove",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "e2e4"),
        new UciWriteScenario(
            "Promotion",
            "8/P6k/8/8/8/8/8/6K1 w - - 0 1",
            "a7a8q"),
        new UciWriteScenario(
            "Chess960Castle",
            "rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1",
            "b1a1",
            Chess960: true),
    ];

    [ParamsSource(nameof(UciWriteScenarios))]
    public UciWriteScenario Scenario { get; set; } = null!;

    public Move Move { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var position = Fen.Parse(Scenario.Fen);
        if (!position.TryParseUciMove(Scenario.Uci, Scenario.Chess960, out var move))
        {
            throw new InvalidOperationException($"{Scenario.Label}: '{Scenario.Uci}' is not legal.");
        }

        Move = move;
        var uci = Uci.Format(Move, Scenario.Chess960);
        if (uci != Scenario.Uci)
        {
            throw new InvalidOperationException($"{Scenario.Label}: expected '{Scenario.Uci}', got '{uci}'.");
        }
    }

    [Benchmark]
    public string WriteUci()
    {
        return Uci.Format(Move, Scenario.Chess960);
    }

    public sealed record UciWriteScenario(string Label, string Fen, string Uci, bool Chess960 = false) : Scenario(Label);
}
