using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class SingleMoveValidationBenchmarks
{
    public static IEnumerable<ValidationScenario> ValidationScenarios =>
    [
        new ValidationScenario(
            "PawnDoublePush",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            Square.e2,
            Square.e4,
            PromotedPieceType.None,
            Legal: true),
        new ValidationScenario(
            "OpenPositionCapture",
            "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1",
            Square.e5,
            Square.f7,
            PromotedPieceType.None,
            Legal: true),
        new ValidationScenario(
            "Castling",
            "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1",
            Square.e1,
            Square.g1,
            PromotedPieceType.None,
            Legal: true),
        new ValidationScenario(
            "EnPassant",
            "4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1",
            Square.e5,
            Square.d6,
            PromotedPieceType.None,
            Legal: true),
        new ValidationScenario(
            "PinnedRejected",
            "4r2k/8/8/8/8/8/4B3/4K3 w - - 0 1",
            Square.e2,
            Square.d3,
            PromotedPieceType.None,
            Legal: false),
    ];

    [ParamsSource(nameof(ValidationScenarios))]
    public ValidationScenario Scenario { get; set; } = null!;

    private Game _game = null!;

    [GlobalSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse(Scenario.Fen));
        if (_game.Position.TryGetLegalMove(Scenario.From, Scenario.To, Scenario.Promotion, out _) != Scenario.Legal)
        {
            throw new InvalidOperationException($"{Scenario.Label}: TryGetLegalMove should return {Scenario.Legal}.");
        }
    }

    [Benchmark]
    public bool TryGetLegalMove() => _game.Position.TryGetLegalMove(Scenario.From, Scenario.To, Scenario.Promotion, out _);

    public sealed record ValidationScenario(
        string Label,
        string Fen,
        Square From,
        Square To,
        PromotedPieceType Promotion,
        bool Legal) : Scenario(Label);
}
