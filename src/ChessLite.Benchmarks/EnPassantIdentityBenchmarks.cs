using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class EnPassantIdentityBenchmarks
{
    public static IEnumerable<DoublePawnPushScenario> DoublePawnPushScenarios =>
    [
        new DoublePawnPushScenario(
            "NoCandidatePawn",
            "7k/3p4/8/8/8/8/8/7K b - - 0 1",
            Square.d7,
            Square.d5),
        new DoublePawnPushScenario(
            "LegalCandidate",
            "7k/3p4/8/4P3/8/8/8/7K b - - 0 1",
            Square.d7,
            Square.d5),
        new DoublePawnPushScenario(
            "PinnedCandidate",
            "7k/5p2/8/r5PK/8/8/8/8 b - - 0 1",
            Square.f7,
            Square.f5),
    ];

    [ParamsSource(nameof(DoublePawnPushScenarios))]
    public DoublePawnPushScenario Scenario { get; set; } = null!;

    private Game _game = null!;
    private Move _move;

    [GlobalSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse(Scenario.Fen));
        if (!_game.Position.TryGetLegalMove(Scenario.From, Scenario.To, PromotedPieceType.None, out _move))
        {
            throw new InvalidOperationException("Benchmark move is not legal.");
        }
    }

    [Benchmark]
    public ulong MakeDoublePawnPushAndUndo()
    {
        _game.MakeMoveUnchecked(_move);
        var hash = _game.Position.ZobristHash;
        _game.UndoMove();
        return hash;
    }

    public sealed record DoublePawnPushScenario(string Label, string Fen, Square From, Square To) : Scenario(Label);
}
