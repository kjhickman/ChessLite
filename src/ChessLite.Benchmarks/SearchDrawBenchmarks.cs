using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

public class SearchDrawBenchmarks
{
    public static IEnumerable<SearchDrawScenario> DrawScenarios =>
    [
        new SearchDrawScenario(
            "Midgame",
            "r1bqkb1r/pppp1ppp/2n2n2/1B2p3/4P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4",
            IsDraw: false),
        new SearchDrawScenario(
            "InsufficientMaterial",
            "k7/8/1K6/8/8/8/8/7N w - - 0 1",
            IsDraw: true),
        new SearchDrawScenario(
            "FiftyMoveClaimable",
            "4k2r/8/8/8/8/8/8/R3K3 w - - 100 51",
            IsDraw: true),
        new SearchDrawScenario(
            "ThreefoldRepetition",
            SampleGames.KnightsFen,
            IsDraw: true,
            RepetitionCycles: 2),
    ];

    [ParamsSource(nameof(DrawScenarios))]
    public SearchDrawScenario Scenario { get; set; } = null!;

    private Game _game = null!;

    [GlobalSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse(Scenario.Fen));

        SampleGames.ShuffleKnights(_game, 4 * Scenario.RepetitionCycles);

        if (_game.IsSearchDraw(plyFromRoot: 0) != Scenario.IsDraw)
        {
            throw new InvalidOperationException($"{Scenario.Label}: IsSearchDraw should return {Scenario.IsDraw}.");
        }
    }

    [Benchmark]
    public bool IsSearchDraw()
    {
        return _game.IsSearchDraw(plyFromRoot: 0);
    }

    public sealed record SearchDrawScenario(
        string Label,
        string Fen,
        bool IsDraw,
        int RepetitionCycles = 0) : Scenario(Label);
}
