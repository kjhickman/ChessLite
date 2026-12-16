using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.State;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class SanLineWritingBenchmarks
{
    public static IEnumerable<SanLineScenario> SanLineScenarios =>
    [
        new SanLineScenario(
            "Pv8",
            ["e2e4", "e7e5", "g1f3", "b8c6", "f1b5", "a7a6", "b5a4", "g8f6"]),
        new SanLineScenario(
            "LongGame",
            SampleGames.LongGame),
    ];

    [ParamsSource(nameof(SanLineScenarios))]
    public SanLineScenario Scenario { get; set; } = null!;

    public Position From { get; set; } = null!;

    public Move[] Moves { get; set; } = null!;

    [GlobalSetup]
    public void Setup()
    {
        var game = new Game();
        From = game.Position.Clone();
        Moves = new Move[Scenario.UciMoves.Length];
        for (var ply = 0; ply < Moves.Length; ply++)
        {
            if (!game.Position.TryParseUciMove(Scenario.UciMoves[ply], out Moves[ply]))
            {
                throw new InvalidOperationException(
                    $"{Scenario.Label}: '{Scenario.UciMoves[ply]}' at ply {ply} is not legal.");
            }

            game.MakeMove(Moves[ply]);
        }
    }

    [Benchmark]
    public string WriteSanLine()
    {
        return San.FormatLine(From, Moves);
    }

    public sealed record SanLineScenario(string Label, string[] UciMoves) : Scenario(Label);
}
