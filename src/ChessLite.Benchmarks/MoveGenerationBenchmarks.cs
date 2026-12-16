using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class MoveGenerationBenchmarks
{
    public static IEnumerable<MoveGenerationScenario> MoveGenerationScenarios =>
    [
        new MoveGenerationScenario(
            "StartingPosition",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            Checkers: 0),
        new MoveGenerationScenario(
            "ComplexMiddlegame",
            "r1bqkb1r/pppp1ppp/2n2n2/1B2p3/4P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4",
            Checkers: 0),
        new MoveGenerationScenario(
            "OpenPosition",
            "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1",
            Checkers: 0),
        new MoveGenerationScenario(
            "SingleCheckEvasion",
            "rnbqkbnr/ppp2ppp/8/1B1pp3/4P3/8/PPPP1PPP/RNBQK1NR b KQkq - 1 3",
            Checkers: 1),
        new MoveGenerationScenario(
            "DoubleCheck",
            "rnbqkb1r/pppp2pp/5N2/8/8/8/PPPP1PPP/RNB1RBK1 b kq - 0 1",
            Checkers: 2),
    ];

    [ParamsSource(nameof(MoveGenerationScenarios))]
    public MoveGenerationScenario MoveGenScenario { get; set; } = null!;

    private Game _game = null!;

    [GlobalSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse(MoveGenScenario.Fen));

        var position = _game.Position;
        var whiteToMove = position.SideToMove == PlayerColor.White;
        var king = whiteToMove ? position.WhiteKing : position.BlackKing;
        var opponents = whiteToMove ? position.BlackPieces : position.WhitePieces;
        var checkers = (position.GetAttackersTo(king.GetFirstSquare(), position.AllPieces) & opponents).Count();
        if (checkers != MoveGenScenario.Checkers)
        {
            throw new InvalidOperationException(
                $"{MoveGenScenario.Label} expects {MoveGenScenario.Checkers} checkers but the side to move has {checkers}.");
        }
    }

    [Benchmark]
    public int WriteLegalMoves()
    {
        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        return _game.Position.WriteLegalMoves(moves);
    }

    [Benchmark]
    public int WriteLegalTacticalMoves()
    {
        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        return _game.Position.WriteLegalTacticalMoves(moves);
    }

    [Benchmark]
    public int WriteLegalQuietMoves()
    {
        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        return _game.Position.WriteLegalQuietMoves(moves);
    }

    [Benchmark]
    public bool HasAnyLegalMove() => _game.Position.HasAnyLegalMove();

    public sealed record MoveGenerationScenario(string Label, string Fen, int Checkers) : Scenario(Label);
}
