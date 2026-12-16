using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class GivesCheckBenchmarks
{
    public static IEnumerable<GivesCheckScenario> GivesCheckScenarios =>
    [
        new GivesCheckScenario(
            "NoCheck",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "g1f3",
            GivesCheck: false),
        new GivesCheckScenario(
            "KnightCheck",
            "4k3/8/8/8/4N3/8/8/4K3 w - - 0 1",
            "e4f6",
            GivesCheck: true),
        new GivesCheckScenario(
            "DiscoveredCheck",
            "4k3/8/8/8/8/8/4N3/4R1K1 w - - 0 1",
            "e2c3",
            GivesCheck: true),
        new GivesCheckScenario(
            "CastleCheck",
            "5k2/8/8/8/8/8/8/4K2R w K - 0 1",
            "e1g1",
            GivesCheck: true),
        new GivesCheckScenario(
            "EnPassantCheck",
            "8/8/8/R2pP2k/8/8/8/4K3 w - d6 0 1",
            "e5d6",
            GivesCheck: true),
    ];

    [ParamsSource(nameof(GivesCheckScenarios))]
    public GivesCheckScenario Scenario { get; set; } = null!;

    private Position _position = null!;
    private Move _move;

    [GlobalSetup]
    public void Setup()
    {
        var game = new Game(Fen.Parse(Scenario.Fen));
        if (!game.Position.TryParseUciMove(Scenario.UciMove, out _move))
        {
            throw new InvalidOperationException($"{Scenario.Label}: {Scenario.UciMove} is not legal.");
        }

        game.MakeMoveUnchecked(_move);
        var checks = game.Position.IsInCheck();
        game.UndoMove();
        if (checks != Scenario.GivesCheck)
        {
            throw new InvalidOperationException(
                $"{Scenario.Label}: {Scenario.UciMove} gives check is {checks}, expected {Scenario.GivesCheck}.");
        }

        _position = game.Position;
    }

    [Benchmark]
    public bool GivesCheck() => _position.GivesCheck(_move);

    public sealed record GivesCheckScenario(string Label, string Fen, string UciMove, bool GivesCheck) : Scenario(Label);
}
