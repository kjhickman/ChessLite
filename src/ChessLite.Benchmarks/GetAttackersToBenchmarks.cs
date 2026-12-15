using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class GetAttackersToBenchmarks
{
    private const string Kiwipete = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1";

    public static IEnumerable<AttackersToScenario> AttackersToScenarios =>
    [
        new AttackersToScenario("ContestedSquare", Kiwipete, Square.d5, Contested: true),
        new AttackersToScenario("UnattackedSquare", Kiwipete, Square.a5, Contested: false),
    ];

    [ParamsSource(nameof(AttackersToScenarios))]
    public AttackersToScenario Scenario { get; set; } = null!;

    private Position _position = null!;

    [GlobalSetup]
    public void Setup()
    {
        _position = Fen.Parse(Scenario.Fen);

        var attackers = _position.GetAttackersTo(Scenario.Square, _position.AllPieces);
        var contested = attackers.Intersects(_position.WhitePieces) && attackers.Intersects(_position.BlackPieces);
        var matches = Scenario.Contested ? contested : attackers.IsEmpty();
        if (!matches)
        {
            throw new InvalidOperationException(
                $"{Scenario.Label}: {Scenario.Square} has attackers {(ulong)attackers:X16}, which does not match the label.");
        }
    }

    [Benchmark]
    public Bitboard GetAttackersTo() => _position.GetAttackersTo(Scenario.Square, _position.AllPieces);

    public sealed record AttackersToScenario(string Label, string Fen, Square Square, bool Contested) : Scenario(Label);
}
