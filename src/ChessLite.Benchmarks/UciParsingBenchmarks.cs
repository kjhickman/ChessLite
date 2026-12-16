using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class UciParsingBenchmarks
{
    public static IEnumerable<UciScenario> UciScenarios =>
    [
        new UciScenario(
            "QuietMove",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "e2e4"),
        new UciScenario(
            "Capture",
            "r1bqkbnr/pppp1ppp/2n5/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 2 3",
            "f3e5"),
        new UciScenario(
            "ShortCastle",
            "r1bqkb1r/pppp1ppp/2n2n2/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4",
            "e1g1"),
        new UciScenario(
            "EnPassant",
            "rnbqkbnr/ppp1pppp/8/3pP3/8/8/PPPP1PPP/RNBQKBNR w KQkq d6 0 2",
            "e5d6"),
        new UciScenario(
            "Promotion",
            "8/P6k/8/8/8/8/8/6K1 w - - 0 1",
            "a7a8q"),
        new UciScenario(
            "Chess960Castle",
            "rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1",
            "b1a1",
            Chess960: true),
        new UciScenario(
            "IllegalWellFormed",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "e2e5",
            Outcome: UciOutcome.Illegal),
        new UciScenario(
            "Malformed",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "e2e9",
            Outcome: UciOutcome.Malformed),
    ];

    [ParamsSource(nameof(UciScenarios))]
    public UciScenario Scenario { get; set; } = null!;

    private Game _game = null!;

    [GlobalSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse(Scenario.Fen));
        var wellFormed = UciParser.TryParse(Scenario.Uci, out _, out _, out _);
        var legal = _game.Position.TryParseUciMove(Scenario.Uci, Scenario.Chess960, out var move);
        var outcome = legal ? UciOutcome.Legal : wellFormed ? UciOutcome.Illegal : UciOutcome.Malformed;
        if (outcome != Scenario.Outcome)
        {
            throw new InvalidOperationException(
                $"{Scenario.Label}: expected '{Scenario.Uci}' to be {Scenario.Outcome}, got {outcome}.");
        }

        if (Scenario.Chess960 && move.SpecialMoveType is not (SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle))
        {
            throw new InvalidOperationException($"{Scenario.Label}: expected '{Scenario.Uci}' to be a castle.");
        }
    }

    [Benchmark]
    public Move ParseUci()
    {
        _game.Position.TryParseUciMove(Scenario.Uci, Scenario.Chess960, out var move);
        return move;
    }

    public enum UciOutcome
    {
        Legal,
        Illegal,
        Malformed,
    }

    public sealed record UciScenario(
        string Label,
        string Fen,
        string Uci,
        bool Chess960 = false,
        UciOutcome Outcome = UciOutcome.Legal) : Scenario(Label);
}
