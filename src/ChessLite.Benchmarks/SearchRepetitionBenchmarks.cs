using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(invocationCount: 5_000_000)]
public class SearchRepetitionBenchmarks
{
    private Game _game = null!;

    [GlobalSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse("4k1n1/8/8/8/8/8/8/1N2K3 w - - 0 1"), historyCapacity: 8);

        var cycle = new[]
        {
            Move.CreateQuiet(Square.b1, Square.d2, PieceType.WhiteKnight),
            Move.CreateQuiet(Square.g8, Square.f6, PieceType.BlackKnight),
            Move.CreateQuiet(Square.d2, Square.b1, PieceType.WhiteKnight),
            Move.CreateQuiet(Square.f6, Square.g8, PieceType.BlackKnight),
        };

        for (var i = 0; i < 2; i++)
        {
            foreach (var move in cycle)
            {
                _game.MakeMoveUnchecked(move);
            }
        }
    }

    [Benchmark]
    public bool IsSearchRepetition()
    {
        return _game.IsSearchRepetition(plyFromRoot: 8);
    }
}
