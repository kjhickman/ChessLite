using System.Collections.Immutable;
using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class SanLineParsingBenchmarks
{
    public static IEnumerable<SanLineWritingBenchmarks.SanLineScenario> SanLineScenarios =>
        SanLineWritingBenchmarks.SanLineScenarios;

    [ParamsSource(nameof(SanLineScenarios))]
    public SanLineWritingBenchmarks.SanLineScenario Scenario { get; set; } = null!;

    private Position _from = null!;
    private string _line = null!;

    [GlobalSetup]
    public void Setup()
    {
        var writing = new SanLineWritingBenchmarks { Scenario = Scenario };
        writing.Setup();
        _from = writing.From;
        _line = San.FormatLine(_from, writing.Moves);
        if (!San.TryParseLine(_from, _line, out var moves) || !moves.AsSpan().SequenceEqual(writing.Moves))
        {
            throw new InvalidOperationException($"{Scenario.Label}: '{_line}' does not read back as the moves it was written from.");
        }
    }

    [Benchmark]
    public ImmutableArray<Move> ParseSanLine()
    {
        San.TryParseLine(_from, _line, out var moves);
        return moves;
    }
}
