using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(invocationCount: 5_000_000)]
public class NullMoveBenchmarks
{
    public static IEnumerable<NullMoveScenario> NullMoveScenarios =>
    [
        new NullMoveScenario(
            "NoEnPassant",
            "r1bqk2r/pppp1ppp/2n2n2/1B2p3/4P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4"),
        new NullMoveScenario(
            "LegalEnPassant",
            "7k/8/8/3pP3/8/8/8/7K w - d6 0 1"),
    ];

    [ParamsSource(nameof(NullMoveScenarios))]
    public NullMoveScenario Scenario { get; set; } = null!;

    private Game _game = null!;

    [IterationSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse(Scenario.Fen), historyCapacity: 1);
    }

    [Benchmark]
    public ulong MakeNullMoveAndUndo()
    {
        _game.MakeNullMoveUnchecked();
        var hash = _game.Position.ZobristHash;
        _game.UndoMove();
        return hash;
    }

    public class NullMoveScenario(string label, string fen)
    {
        public string Label { get; } = label;
        public string Fen { get; } = fen;

        public override string ToString() => Label;
    }
}
