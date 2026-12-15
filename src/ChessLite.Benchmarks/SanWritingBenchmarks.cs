using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.State;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class SanWritingBenchmarks
{
    public static IEnumerable<SanWriteScenario> SanWriteScenarios =>
    [
        new SanWriteScenario(
            "PawnQuiet",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "e2e4",
            "e4"),
        new SanWriteScenario(
            "Capture",
            "r1bqkbnr/pppp1ppp/2n5/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 2 3",
            "f3e5",
            "Nxe5"),
        new SanWriteScenario(
            "Castle",
            "r1bqkb1r/pppp1ppp/2n2n2/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4",
            "e1g1",
            "O-O"),
        new SanWriteScenario(
            "Check",
            "r1bqkbnr/pppp1ppp/2n5/4p2Q/4P3/8/PPPP1PPP/RNB1KBNR w KQkq - 2 3",
            "h5f7",
            "Qxf7+"),
        new SanWriteScenario(
            "Checkmate",
            "r1bqkb1r/pppp1ppp/2n2n2/4p2Q/2B1P3/8/PPPP1PPP/RNB1K1NR w KQkq - 4 4",
            "h5f7",
            "Qxf7#"),
        new SanWriteScenario(
            "Promotion",
            "8/P6k/8/8/8/8/8/6K1 w - - 0 1",
            "a7a8q",
            "a8=Q"),
        new SanWriteScenario(
            "Disambiguation",
            "rnbqkbnr/1pppppp1/7p/pN6/8/8/PPPPPPPP/RNBQKB1R w KQkq - 0 4",
            "b1c3",
            "N1c3"),
    ];

    [ParamsSource(nameof(SanWriteScenarios))]
    public SanWriteScenario Scenario { get; set; } = null!;

    public Position Position { get; set; } = null!;

    public Move Move { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        Position = Fen.Parse(Scenario.Fen);
        if (!Position.TryParseUciMove(Scenario.Uci, out var move))
        {
            throw new InvalidOperationException($"{Scenario.Label}: '{Scenario.Uci}' is not legal.");
        }

        Move = move;
        var san = San.Format(Position, Move);
        if (san != Scenario.ExpectedSan)
        {
            throw new InvalidOperationException($"{Scenario.Label}: expected '{Scenario.ExpectedSan}', got '{san}'.");
        }
    }

    [Benchmark]
    public string WriteSan()
    {
        return San.Format(Position, Move);
    }

    public sealed record SanWriteScenario(string Label, string Fen, string Uci, string ExpectedSan) : Scenario(Label);
}
