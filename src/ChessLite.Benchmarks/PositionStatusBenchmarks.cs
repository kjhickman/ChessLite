using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;
using ChessLite.State;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class PositionStatusBenchmarks
{
    public static IEnumerable<PositionStatusScenario> StatusScenarios =>
    [
        new PositionStatusScenario(
            "StartingPosition",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            IsInCheck: false,
            HasLegalMoves: true,
            HasInsufficientMaterial: false),
        new PositionStatusScenario(
            "Midgame",
            "r1bqkb1r/pppp1ppp/2n2n2/1B2p3/4P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4",
            IsInCheck: false,
            HasLegalMoves: true,
            HasInsufficientMaterial: false),
        new PositionStatusScenario(
            "Checkmate",
            "rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3",
            IsInCheck: true,
            HasLegalMoves: false,
            HasInsufficientMaterial: false),
        new PositionStatusScenario(
            "Stalemate",
            "k7/8/1Q6/8/8/8/8/7K b - - 0 1",
            IsInCheck: false,
            HasLegalMoves: false,
            HasInsufficientMaterial: false),
        new PositionStatusScenario(
            "InsufficientMaterial",
            "k7/8/1K6/8/8/8/8/7N w - - 0 1",
            IsInCheck: false,
            HasLegalMoves: true,
            HasInsufficientMaterial: true),
    ];

    [ParamsSource(nameof(StatusScenarios))]
    public PositionStatusScenario Scenario { get; set; } = null!;

    private Position _position = null!;

    [GlobalSetup]
    public void Setup()
    {
        _position = Fen.Parse(Scenario.Fen);
        var status = _position.GetPositionStatus();
        if (status.IsInCheck != Scenario.IsInCheck
            || status.HasLegalMoves != Scenario.HasLegalMoves
            || status.HasInsufficientMaterial != Scenario.HasInsufficientMaterial)
        {
            throw new InvalidOperationException($"{Scenario.Label}: position status {status} does not match the label.");
        }
    }

    [Benchmark]
    public PositionStatus GetPositionStatus() => _position.GetPositionStatus();

    public sealed record PositionStatusScenario(
        string Label,
        string Fen,
        bool IsInCheck,
        bool HasLegalMoves,
        bool HasInsufficientMaterial) : Scenario(Label);
}
