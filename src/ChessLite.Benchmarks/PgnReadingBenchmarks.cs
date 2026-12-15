using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class PgnReadingBenchmarks
{
    private const int GameCount = 1_000;

    private static readonly int[] ShortPlyCounts = [8, 11, 14, 17, 20, 23, 26, 29, 32];

    private static readonly int[] LongPlyCounts = [57, 61, 65, 69, 73, 77, 81, 85, 87];

    private static readonly int[] FenStartPlies = [20, 26, 32, 38, 44, 50, 56, 62, 68];

    public static IEnumerable<PgnFileScenario> PgnFileScenarios =>
    [
        new PgnFileScenario(
            "ShortGames",
            [
                "[Event \"Bench\"]\n[Site \"?\"]\n[Date \"2026.01.01\"]\n[Round \"1\"]\n[White \"A\"]\n[Black \"B\"]\n[Result \"1/2-1/2\"]\n\n"
                + "1. e4 e5 2. Nf3 Nf6 3. Bc4 Bc5 4. O-O O-O 5. Nc3 a6 6. d3 a5 7. Bd2 a4 8. Qe2 a3 9. Rae1 1/2-1/2",
                .. ShortPlyCounts.Select(plies => SamplePgn.Format(SamplePgn.LongGameAfter(plies))),
            ]),
        new PgnFileScenario(
            "FenTag",
            [
                "[Event \"Bench\"]\n[Result \"*\"]\n[SetUp \"1\"]\n[FEN \"8/8/8/8/8/8/4K3/7k w - - 0 1\"]\n\n1. Kf2 Kh2 2. Kf3 Kh3 *",
                .. FenStartPlies.Select((start, i) => SamplePgn.Format(SamplePgn.LongGameFrom(start, 4 + i))),
            ]),
        new PgnFileScenario(
            "EngineComments",
            [
                "[Event \"Bench\"]\n[White \"Engine A\"]\n[Black \"Engine B\"]\n[Result \"*\"]\n\n"
                + "1. e4 {book} e5 {book} 2. Nf3 {+0.31/18 1.2s} Nc6 {-0.22/17 0.9s} 3. Bb5 {+0.35/19 1.4s} a6 {-0.30/18 1.1s} *",
                .. ShortPlyCounts.Select(plies => SamplePgn.Format(SamplePgn.LongGameAfter(plies), SamplePgn.EngineComments(plies))),
            ]),
        new PgnFileScenario(
            "LongGames",
            [.. LongPlyCounts.Select(plies => SamplePgn.Format(SamplePgn.LongGameAfter(plies)))]),
    ];

    [ParamsSource(nameof(PgnFileScenarios))]
    public PgnFileScenario Scenario { get; set; } = null!;

    private string _file = null!;

    [GlobalSetup]
    public void Setup()
    {
        var games = Scenario.Games;
        if (games.Distinct().Count() != games.Length)
        {
            throw new InvalidOperationException($"{Scenario.Label} repeats a game.");
        }

        var random = new Random(1);
        var order = new int[GameCount];
        for (var i = 0; i < GameCount; i++)
        {
            do
            {
                order[i] = random.Next(games.Length);
            }
            while (i > 0 && order[i] == order[i - 1]);
        }

        _file = string.Join("\n\n", order.Select(index => games[index])) + "\n";

        var parsed = 0;
        foreach (var entry in Pgn.ReadGames(new StringReader(_file)))
        {
            if (!entry.TryParse(out _))
            {
                throw new InvalidOperationException($"{Scenario.Label} game {parsed + 1} does not parse.");
            }

            parsed++;
        }

        if (parsed != GameCount)
        {
            throw new InvalidOperationException($"{Scenario.Label} read {parsed} games, expected {GameCount}.");
        }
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

    public sealed record PgnFileScenario(string Label, string[] Games) : Scenario(Label);
}
