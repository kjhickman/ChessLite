using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.State;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class PolyglotDecodeMoveBenchmarks
{
    private const string PromotionCodes = " nbrq";

    public static IEnumerable<BookMoveScenario> BookMoveScenarios =>
    [
        new BookMoveScenario(
            "QuietMove",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "g1f3",
            Legal: true),
        new BookMoveScenario(
            "CastleKingTakesRook",
            "r1bqkb1r/pppp1ppp/2n2n2/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4",
            "e1h1",
            Legal: true),
        new BookMoveScenario(
            "Promotion",
            "8/P6k/8/8/8/8/8/6K1 w - - 0 1",
            "a7a8q",
            Legal: true),
        new BookMoveScenario(
            "IllegalMove",
            "rnbqk1nr/pppp1ppp/8/4p3/1b1P4/2N5/PPP1PPPP/R1BQKBNR w KQkq - 2 3",
            "c3e4",
            Legal: false),
    ];

    [ParamsSource(nameof(BookMoveScenarios))]
    public BookMoveScenario Scenario { get; set; } = null!;

    private Position _position = null!;
    private ushort _bookMove;

    [GlobalSetup]
    public void Setup()
    {
        _position = Fen.Parse(Scenario.Fen);
        _bookMove = Encode(Scenario.BookMove);
        var decoded = Polyglot.TryDecodeMove(_position, _bookMove, out var move);
        if (decoded != Scenario.Legal || (decoded && Uci.Format(move, chess960: true) != Scenario.BookMove))
        {
            throw new InvalidOperationException($"{Scenario.Label} decoded {Scenario.BookMove} as {(decoded ? Uci.Format(move, chess960: true) : "no legal move")}.");
        }
    }

    [Benchmark]
    public Move TryDecodeMove()
    {
        Polyglot.TryDecodeMove(_position, _bookMove, out var move);
        return move;
    }

    private static ushort Encode(string uciMove)
    {
        var from = SquareIndex(uciMove[0], uciMove[1]);
        var to = SquareIndex(uciMove[2], uciMove[3]);
        var promotion = uciMove.Length == 5 ? PromotionCodes.IndexOf(uciMove[4]) : 0;
        return (ushort)((promotion << 12) | (from << 6) | to);
    }

    private static int SquareIndex(char file, char rank) => (rank - '1') * 8 + (file - 'a');

    public sealed record BookMoveScenario(string Label, string Fen, string BookMove, bool Legal) : Scenario(Label);
}
