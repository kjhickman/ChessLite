using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class PgnReadingBenchmarks
{
    private const int GameCount = 1_000;

    public static IEnumerable<PgnFileScenario> PgnFileScenarios =>
    [
        new PgnFileScenario(
            "SevenTagRoster",
            "[Event \"Bench\"]\n[Site \"?\"]\n[Date \"2026.01.01\"]\n[Round \"1\"]\n[White \"A\"]\n[Black \"B\"]\n[Result \"1/2-1/2\"]\n\n"
            + "1. e4 e5 2. Nf3 Nf6 3. Bc4 Bc5 4. O-O O-O 5. Nc3 a6 6. d3 a5 7. Bd2 a4 8. Qe2 a3 9. Rae1 1/2-1/2"),
        new PgnFileScenario(
            "FenTag",
            "[Event \"Bench\"]\n[Result \"*\"]\n[SetUp \"1\"]\n[FEN \"8/8/8/8/8/8/4K3/7k w - - 0 1\"]\n\n1. Kf2 Kh2 2. Kf3 Kh3 *"),
        new PgnFileScenario(
            "EngineComments",
            "[Event \"Bench\"]\n[White \"Engine A\"]\n[Black \"Engine B\"]\n[Result \"*\"]\n\n"
            + "1. e4 {book} e5 {book} 2. Nf3 {+0.31/18 1.2s} Nc6 {-0.22/17 0.9s} 3. Bb5 {+0.35/19 1.4s} a6 {-0.30/18 1.1s} *"),
    ];

    [ParamsSource(nameof(PgnFileScenarios))]
    public PgnFileScenario Scenario { get; set; } = null!;

    private string _file = null!;

    [GlobalSetup]
    public void Setup()
    {
        _file = string.Join("\n\n", Enumerable.Repeat(Scenario.Game, GameCount)) + "\n";
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = GameCount)]
    public int ReadHeaders()
    {
        var count = 0;
        foreach (var entry in Pgn.ReadGames(new StringReader(_file)))
        {
            count += entry.Headers.Count;
        }

        return count;
    }

    [Benchmark(OperationsPerInvoke = GameCount)]
    public int ReadAndParseGames()
    {
        var count = 0;
        foreach (var entry in Pgn.ReadGames(new StringReader(_file)))
        {
            if (entry.TryParse(out var record))
            {
                count += record.Mainline.Count;
            }
        }

        return count;
    }

    public class PgnFileScenario(string label, string game)
    {
        public string Label { get; } = label;
        public string Game { get; } = game;

        public override string ToString() => Label;
    }
}
