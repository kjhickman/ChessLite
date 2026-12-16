using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class SanParsingBenchmarks
{
    private const string DisambiguationFen = "rnbqkbnr/1pppppp1/7p/pN6/8/8/PPPPPPPP/RNBQKB1R w KQkq - 0 4";

    public static IEnumerable<SanScenario> SanScenarios =>
    [
        new SanScenario(
            "PawnQuiet",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "e4"),
        new SanScenario(
            "KnightMove",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "Nf3"),
        new SanScenario(
            "Capture",
            "r1bqkbnr/pppp1ppp/2n5/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 2 3",
            "Nxe5"),
        new SanScenario(
            "Castle",
            "r1bqkb1r/pppp1ppp/2n2n2/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4",
            "O-O"),
        new SanScenario(
            "Check",
            "r1bqkbnr/pppp1ppp/2n5/4p2Q/4P3/8/PPPP1PPP/RNB1KBNR w KQkq - 2 3",
            "Qxf7+"),
        new SanScenario(
            "Promotion",
            "8/P6k/8/8/8/8/8/6K1 w - - 0 1",
            "a8=Q"),
        new SanScenario(
            "DisambiguationByRank",
            DisambiguationFen,
            "N1c3"),
        new SanScenario(
            "Illegal",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "Ke2",
            SanOutcome.Illegal),
        new SanScenario(
            "Ambiguous",
            DisambiguationFen,
            "Nc3",
            SanOutcome.Ambiguous),
        new SanScenario(
            "Malformed",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "Nf9",
            SanOutcome.Malformed),
    ];

    [ParamsSource(nameof(SanScenarios))]
    public SanScenario Scenario { get; set; } = null!;

    private Game _game = null!;

    [GlobalSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse(Scenario.Fen));
        SanParser.TryMatch(_game.Position, Scenario.San, out _, out var error);
        var outcome = error switch
        {
            SanError.None => SanOutcome.Legal,
            SanError.NoLegalMove or SanError.NoLegalCastle => SanOutcome.Illegal,
            SanError.Ambiguous => SanOutcome.Ambiguous,
            _ => SanOutcome.Malformed,
        };
        if (outcome != Scenario.Outcome)
        {
            throw new InvalidOperationException(
                $"{Scenario.Label}: expected '{Scenario.San}' to be {Scenario.Outcome}, got {outcome} ({error}).");
        }
    }

    [Benchmark]
    public Move ParseSan()
    {
        _game.Position.TryParseSanMove(Scenario.San, out var move);
        return move;
    }

    public enum SanOutcome
    {
        Legal,
        Illegal,
        Ambiguous,
        Malformed,
    }

    public sealed record SanScenario(string Label, string Fen, string San, SanOutcome Outcome = SanOutcome.Legal) : Scenario(Label);
}
