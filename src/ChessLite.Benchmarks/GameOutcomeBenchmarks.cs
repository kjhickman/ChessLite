using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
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
            "rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3",
            ExpectedTermination: GameTermination.Checkmate),
        new GameOutcomeScenario(
            "Stalemate",
            "k7/8/1Q6/8/8/8/8/7K b - - 0 1",
            ExpectedTermination: GameTermination.Stalemate),
        new GameOutcomeScenario(
            "InsufficientMaterial",
            "k7/8/1K6/8/8/8/8/7N w - - 0 1",
            ExpectedTermination: GameTermination.InsufficientMaterial),
        new GameOutcomeScenario(
            "SeventyFiveMoveRule",
            "4k2r/8/8/8/8/8/8/R3K3 w - - 150 76",
            ExpectedTermination: GameTermination.SeventyFiveMoveRule),
        new GameOutcomeScenario(
            "FivefoldRepetition",
            RepetitionFen,
            RepetitionCycles: 4,
            ExpectedTermination: GameTermination.FivefoldRepetition),
    ];

    [ParamsSource(nameof(GetOutcomeScenarios))]
    public GameOutcomeScenario OutcomeScenario { get; set; } = null!;

    private Game _game = null!;

    [GlobalSetup]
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

        var outcome = _game.GetOutcome();
        if (outcome?.Termination != OutcomeScenario.ExpectedTermination)
        {
            throw new InvalidOperationException(
                $"{OutcomeScenario.Label}: expected termination {OutcomeScenario.ExpectedTermination?.ToString() ?? "ongoing"}, got {outcome?.Termination.ToString() ?? "ongoing"}.");
        }
    }

    [Benchmark]
    public GameOutcome? GetOutcome()
    {
        return _game.GetOutcome();
    }

    public sealed record GameOutcomeScenario(
        string Label,
        string Fen,
        int RepetitionCycles = 0,
        GameTermination? ExpectedTermination = null) : Scenario(Label);
}
