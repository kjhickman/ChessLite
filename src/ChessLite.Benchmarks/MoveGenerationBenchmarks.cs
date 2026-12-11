using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class MoveGenerationBenchmarks
{
    public static IEnumerable<FenScenario> MoveGenerationScenarios =>
    [
        new FenScenario(
            "StartingPosition",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"),
        new FenScenario(
            "ComplexMiddlegame",
            "r1bqkb1r/pppp1ppp/2n2n2/1B2p3/4P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4"),
        new FenScenario(
            "OpenPosition",
            "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1"),
        new FenScenario(
            "UnavailableEnPassant",
            "4k3/8/8/8/4P3/8/8/4K3 b - e3 0 1"),
        new FenScenario(
            "SamePositionWithoutEnPassant",
            "4k3/8/8/8/4P3/8/8/4K3 b - - 0 1"),
    ];

    [ParamsSource(nameof(MoveGenerationScenarios))]
    public FenScenario MoveGenScenario { get; set; } = null!;

    private Game _game = null!;

    [GlobalSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse(MoveGenScenario.Fen));
    }

    [Benchmark]
    public int GetLegalMoves()
    {
        var count = 0;
        foreach (var move in _game.GetLegalMoves())
        {
            count++;
        }
        return count;
    }

    [Benchmark]
    public int WriteLegalMoves()
    {
        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        return _game.WriteLegalMoves(moves);
    }

    [Benchmark]
    public int WriteLegalTacticalMoves()
    {
        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        return _game.WriteLegalTacticalMoves(moves);
    }

    [Benchmark]
    public int WriteLegalQuietMoves()
    {
        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        return _game.WriteLegalQuietMoves(moves);
    }

    [Benchmark]
    public bool HasAnyLegalMove() => _game.HasAnyLegalMove();
}
