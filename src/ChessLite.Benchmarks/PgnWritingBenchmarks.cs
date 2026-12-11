using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class PgnWritingBenchmarks
{
    private const string ShortEngineComment = "+0.35/18 1.2s";

    private const string LongEngineComment =
        "+0.35/18 1.2s e4 e5 Nf3 Nc6 Bb5 a6 Ba4 Nf6 O-O Be7 Re1 b5 Bb3 d6 c3 O-O h3 Nb8 d4 Nbd7 Nbd2 Bb7 Bc2 Re8 Nf1 Bf8 Ng3 g6";

    private static readonly string[] LongGame =
    [
        "e2e4", "d7d6", "d2d4", "g8f6", "b1c3", "g7g6", "c1e3", "f8g7", "d1d2", "c7c6", "f2f3", "b7b5",
        "g1e2", "b8d7", "e3h6", "g7h6", "d2h6", "c8b7", "a2a3", "e7e5", "e1c1", "d8e7", "c1b1", "a7a6",
        "e2c1", "e8c8", "c1b3", "e5d4", "d1d4", "c6c5", "d4d1", "d7b6", "g2g3", "c8b8", "b3a5", "b7a8",
        "f1h3", "d6d5", "h6f4", "b8a7", "h1e1", "d5d4", "c3d5", "b6d5", "e4d5", "e7d6", "d1d4", "c5d4",
        "e1e7", "a7b6", "f4d4", "b6a5", "b2b4", "a5a4", "d4c3", "d6d5", "e7a7", "a8b7", "a7b7", "d5c4",
        "c3f6", "a4a3", "f6a6", "a3b4", "c2c3", "b4c3", "a6a1", "c3d2", "a1b2", "d2d1", "h3f1", "d8d2",
        "b7d7", "d2d7", "f1c4", "b5c4", "b2h8", "d7d3", "h8a8", "c4c3", "a8a4", "d1e1", "f3f4", "f7f5",
        "b1c1", "d3d2", "a4a7",
    ];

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
            LongGame),
        new PgnWriteScenario(
            "LongGameEngineComments",
            LongGame,
            [.. LongGame.Select((_, ply) => ply % 8 == 0 ? LongEngineComment : ShortEngineComment)]),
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
