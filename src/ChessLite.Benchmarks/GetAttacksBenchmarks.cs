using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class GetAttacksBenchmarks
{
    public static IEnumerable<FenScenario> GetAttacksScenarios =>
    [
        new FenScenario(
            "StartingPosition",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"),
        new FenScenario(
            "Kiwipete",
            "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1"),
        new FenScenario(
            "Endgame",
            "3K4/3P1k2/8/8/8/8/4R3/2r5 w - - 0 1"),
    ];

    [ParamsSource(nameof(GetAttacksScenarios))]
    public FenScenario Scenario { get; set; } = null!;

    private Position _position = null!;

    [GlobalSetup]
    public void Setup()
    {
        _position = Fen.Parse(Scenario.Fen);
    }

    [Benchmark]
    public Bitboard GetAttacks() => _position.GetAttacks(_position.SideToMove);
}
