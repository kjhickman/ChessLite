using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class PerftBenchmarks
{
    public static IEnumerable<PositionParam> PositionSource =>
    [
        new PositionParam("StartingPosition", "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 5),
        new PositionParam("GeneralEndgame", "8/8/1k6/6N1/1pp3P1/1P3K1p/8/8 w - - 0 9", 6),
        new PositionParam("BishopAndPawnEndgame", "8/8/8/5KB1/p7/P5k1/8/8 w - - 0 1", 7),
        new PositionParam("RookAndPawnEndgame", "3K4/3P1k2/8/8/8/8/4R3/2r5 w - - 0 1", 6),
    ];

    [ParamsSource(nameof(PositionSource))]
    public PositionParam Position { get; set; } = null!;

    private Game _game = null!;

    [GlobalSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse(Position.Fen));
    }

    [Benchmark]
    public long Perft()
    {
        return PerftCounter.CountNodes(_game, Position.Depth);
    }

    public sealed record PositionParam(string Label, string Fen, int Depth) : Scenario(Label);
}
