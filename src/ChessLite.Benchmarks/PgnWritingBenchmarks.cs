using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class PgnWritingBenchmarks
{
    private const string ShortEngineComment = "+0.35/18 1.2s";

    private const string LongEngineComment =
        "+0.35/18 1.2s e4 e5 Nf3 Nc6 Bb5 a6 Ba4 Nf6 O-O Be7 Re1 b5 Bb3 d6 c3 O-O h3 Nb8 d4 Nbd7 Nbd2 Bb7 Bc2 Re8 Nf1 Bf8 Ng3 g6";

    public static IEnumerable<PgnWriteScenario> PgnWriteScenarios =>
    [
        new PgnWriteScenario(
            "ShortMainline",
            ["e2e4", "e7e5", "g1f3", "b8c6"]),
        new PgnWriteScenario(
            "Castle",
            ["g1f3", "g8f6", "g2g3", "g7g6", "f1g2", "f8g7", "e1g1"]),
        new PgnWriteScenario(
            "Checkmate",
            ["f2f3", "e7e5", "g2g4", "d8h4"]),
        new PgnWriteScenario(
            "Promotion",
            ["a2a4", "h7h5", "a4a5", "h5h4", "a5a6", "h4h3", "a6b7", "h3g2", "b7a8q"]),
        new PgnWriteScenario(
            "DisambiguationMainline",
            ["e2e4", "e7e5", "g1f3", "g8f6", "f1c4", "f8c5", "e1g1", "e8g8", "b1c3", "a7a6", "d2d3", "a6a5", "c1d2", "a5a4", "d1e2", "a4a3", "a1e1"]),
        new PgnWriteScenario(
            "LongGame",
            SampleGames.LongGame),
        new PgnWriteScenario(
            "LongGameEngineComments",
            SampleGames.LongGame,
            [.. SampleGames.LongGame.Select((_, ply) => ply % 8 == 0 ? LongEngineComment : ShortEngineComment)]),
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
