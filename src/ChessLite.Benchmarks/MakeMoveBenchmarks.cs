using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class MakeMoveBenchmarks
{
    private const int MoveBufferSize = Move.MaxLegalMoves;

    public static IEnumerable<FenScenario> MakeMoveScenarios =>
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
            "PromotionPosition",
            "8/P6k/8/8/8/8/6Kp/8 w - - 0 1"),
        new FenScenario(
            "EnPassantPosition",
            "8/8/8/3pP3/8/8/8/4K2k w - d6 0 1"),
    ];

    [ParamsSource(nameof(MakeMoveScenarios))]
    public FenScenario Scenario { get; set; } = null!;

    private readonly Move[] _moves = new Move[MoveBufferSize];
    private Game _game = null!;
    private int _moveCount;

    [GlobalSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse(Scenario.Fen));

        Span<Move> moves = stackalloc Move[MoveBufferSize];
        _moveCount = _game.WriteLegalMoves(moves);
        moves[.._moveCount].CopyTo(_moves);
    }

    [Benchmark]
    public int MakeMoveUncheckedAndUndo()
    {
        for (var i = 0; i < _moveCount; i++)
        {
            _game.MakeMoveUnchecked(_moves[i]);
            _game.UndoMove();
        }

        return _moveCount;
    }

    [Benchmark]
    public int MakeMoveUncheckedAndUndoWithDelta()
    {
        var checksum = 0;
        for (var i = 0; i < _moveCount; i++)
        {
            var move = _moves[i];
            _game.MakeMoveUnchecked(move);
            var makeDelta = MoveDelta.From(move);
            checksum += Sum(makeDelta.Removed) + Sum(makeDelta.Added);
            var undoDelta = MoveDelta.From(move).Reverse();
            _game.UndoMove();
            checksum += Sum(undoDelta.Removed) + Sum(undoDelta.Added);
        }

        return checksum;
    }

    private static int Sum(SquarePieceList entries)
    {
        var sum = 0;
        foreach (var (square, piece) in entries)
        {
            sum += (int)square + (int)piece;
        }

        return sum;
    }
}
