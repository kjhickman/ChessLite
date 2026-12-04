using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(invocationCount: 1_000_000)]
public class GameOutcomeBenchmarks
{
    private const string RepetitionFen = "4k1n1/8/8/8/8/8/8/1N2K3 w - - 0 1";

    public static IEnumerable<GameOutcomeScenario> GetOutcomeScenarios =>
    [
        new GameOutcomeScenario(
            "StartingPosition",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"),
        new GameOutcomeScenario(
            "Midgame",
            "r1bqkb1r/pppp1ppp/2n2n2/1B2p3/4P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4"),
        new GameOutcomeScenario(
            "Checkmate",
            "rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3"),
        new GameOutcomeScenario(
            "Stalemate",
            "k7/8/1Q6/8/8/8/8/7K b - - 0 1"),
        new GameOutcomeScenario(
            "InsufficientMaterial",
            "k7/8/1K6/8/8/8/8/7N w - - 0 1"),
        new GameOutcomeScenario(
            "FiftyMoveClaimable",
            "4k2r/8/8/8/8/8/8/R3K3 w - - 100 51"),
        new GameOutcomeScenario(
            "SeventyFiveMoveRule",
            "4k2r/8/8/8/8/8/8/R3K3 w - - 150 76"),
        new GameOutcomeScenario("ThreefoldRepetition", RepetitionFen, repetitionCycles: 2),
        new GameOutcomeScenario("FivefoldRepetition", RepetitionFen, repetitionCycles: 4),
    ];

    [ParamsSource(nameof(GetOutcomeScenarios))]
    public GameOutcomeScenario OutcomeScenario { get; set; } = null!;

    private Game _game = null!;

    [IterationSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse(OutcomeScenario.Fen));

        for (var cycle = 0; cycle < OutcomeScenario.RepetitionCycles; cycle++)
        {
            _game.MakeUciMove("b1d2");
            _game.MakeUciMove("g8f6");
            _game.MakeUciMove("d2b1");
            _game.MakeUciMove("f6g8");
        }
    }

    [Benchmark(Baseline = true)]
    public GameOutcome? GetOutcome()
    {
        return _game.GetOutcome();
    }

    [Benchmark]
    public bool IsSearchDraw()
    {
        return _game.IsSearchDraw(plyFromRoot: 0);
    }

    public class GameOutcomeScenario(string label, string fen, int repetitionCycles = 0)
    {
        public string Label { get; } = label;
        public string Fen { get; } = fen;
        public int RepetitionCycles { get; } = repetitionCycles;

        public override string ToString() => Label;
    }
}
