using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class PgnWritingBenchmarks
{
    public static IEnumerable<PgnWriteScenario> PgnWriteScenarios =>
    [
        new PgnWriteScenario(
            "ShortMainline",
            ["e2e4", "e7e5", "g1f3", "b8c6"]),
        new PgnWriteScenario(
            "DisambiguationMainline",
            ["e2e4", "e7e5", "g1f3", "g8f6", "f1c4", "f8c5", "e1g1", "e8g8", "b1c3", "a7a6", "d2d3", "a6a5", "c1d2", "a5a4", "d1e2", "a4a3", "a1e1"]),
        new PgnWriteScenario(
            "LongGame",
            SampleGames.LongGame),
        new PgnWriteScenario(
            "LongGameEngineComments",
            SampleGames.LongGame,
            SamplePgn.EngineComments(SampleGames.LongGame.Length)),
    ];

    [ParamsSource(nameof(PgnWriteScenarios))]
    public PgnWriteScenario Scenario { get; set; } = null!;

    public PgnRecord Record { get; set; } = null!;

    [GlobalSetup]
    public void Setup()
    {
        var game = new Game();
        foreach (var move in Scenario.UciMoves)
        {
            game.MakeUciMove(move);
        }

        Record = Pgn.FromGame(game, comments: Scenario.Comments);
    }

    [Benchmark]
    public string WritePgn()
    {
        return Pgn.Format(Record);
    }

    public sealed record PgnWriteScenario(string Label, string[] UciMoves, string?[]? Comments = null) : Scenario(Label);
}
