using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class EpdParsingBenchmarks
{
    private const string Board = "2rr3k/pp3pp1/1nnqbN1p/3pN3/2pP4/2P3Q1/PPB4P/R4RK1 w - -";

    public static IEnumerable<EpdScenario> EpdScenarios =>
    [
        new EpdScenario("NoOperations", "", []),
        new EpdScenario("BestMoveAndId", "bm Qg6; id \"WAC.001\";", ["bm", "id"]),
        new EpdScenario("ClockOperations", "hmvc 12; fmvn 30;", ["hmvc", "fmvn"]),
        new EpdScenario("Malformed", "bm Qg6; id \"WAC.001;", [], Parses: false),
    ];

    [ParamsSource(nameof(EpdScenarios))]
    public EpdScenario Scenario { get; set; } = null!;

    public string Text { get; set; } = null!;

    [GlobalSetup]
    public void Setup()
    {
        if (!Epd.TryParse(Board, out _))
        {
            throw new InvalidOperationException($"{Scenario.Label}: the board fields must parse on their own.");
        }

        Text = $"{Board} {Scenario.Operations}".TrimEnd();
        var parses = Epd.TryParse(Text, out var record);
        if (parses != Scenario.Parses)
        {
            throw new InvalidOperationException(
                $"{Scenario.Label}: expected '{Text}' to {(Scenario.Parses ? "parse" : "fail")}.");
        }

        if (record is not null && !record.Operations.Keys.Order().SequenceEqual(Scenario.Opcodes.Order()))
        {
            throw new InvalidOperationException(
                $"{Scenario.Label}: expected opcodes [{string.Join(", ", Scenario.Opcodes)}], got [{string.Join(", ", record.Operations.Keys)}].");
        }
    }

    [Benchmark]
    public EpdRecord? ParseEpd()
    {
        Epd.TryParse(Text, out var record);
        return record;
    }

    public sealed record EpdScenario(string Label, string Operations, string[] Opcodes, bool Parses = true) : Scenario(Label);
}
