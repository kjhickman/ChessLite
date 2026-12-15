using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class PgnFromGameBenchmarks
{
    public static IEnumerable<FromGameScenario> FromGameScenarios =>
    [
        new FromGameScenario(
            "LongGame",
            null),
        new FromGameScenario(
            "CommentedLongGame",
            SamplePgn.EngineComments(SampleGames.LongGame.Length)),
    ];

    [ParamsSource(nameof(FromGameScenarios))]
    public FromGameScenario Scenario { get; set; } = null!;

    private Game _game = null!;

    [GlobalSetup]
    public void Setup()
    {
        _game = SamplePgn.LongGameAfter(SampleGames.LongGame.Length);
        var record = Pgn.FromGame(_game, headers: SamplePgn.SevenTagRoster, comments: Scenario.Comments);
        if (record.Mainline.Count != SampleGames.LongGame.Length)
        {
            throw new InvalidOperationException($"Expected {SampleGames.LongGame.Length} plies, found {record.Mainline.Count}.");
        }
    }

    [Benchmark]
    public PgnRecord FromGame()
    {
        return Pgn.FromGame(_game, headers: SamplePgn.SevenTagRoster, comments: Scenario.Comments);
    }

    public sealed record FromGameScenario(string Label, string?[]? Comments) : Scenario(Label);
}
