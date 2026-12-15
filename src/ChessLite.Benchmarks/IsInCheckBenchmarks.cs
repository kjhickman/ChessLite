using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class IsInCheckBenchmarks
{
    public static IEnumerable<IsInCheckScenario> IsInCheckScenarios =>
    [
        new IsInCheckScenario(
            "NotInCheck",
            "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1",
            Checker: PieceType.None),
        new IsInCheckScenario(
            "KnightCheck",
            "rnbqkbnr/pppp1ppp/3N4/4p3/8/8/PPPPPPPP/R1BQKBNR b KQkq - 0 3",
            Checker: PieceType.WhiteKnight),
        new IsInCheckScenario(
            "SliderCheck",
            "rnbqkbnr/ppp2ppp/8/1B1pp3/4P3/8/PPPP1PPP/RNBQK1NR b KQkq - 1 3",
            Checker: PieceType.WhiteBishop),
    ];

    [ParamsSource(nameof(IsInCheckScenarios))]
    public IsInCheckScenario Scenario { get; set; } = null!;

    private Position _position = null!;

    [GlobalSetup]
    public void Setup()
    {
        _position = Fen.Parse(Scenario.Fen);

        var whiteToMove = _position.SideToMove == PlayerColor.White;
        var king = whiteToMove ? _position.WhiteKing : _position.BlackKing;
        var opponents = whiteToMove ? _position.BlackPieces : _position.WhitePieces;
        var checkers = _position.GetAttackersTo(king.GetFirstSquare(), _position.AllPieces) & opponents;
        var checker = checkers.IsEmpty() ? PieceType.None : _position.PieceAt(checkers.GetFirstSquare());
        if (checkers.Count() > 1 || checker != Scenario.Checker)
        {
            throw new InvalidOperationException(
                $"{Scenario.Label} expects checker {Scenario.Checker} but found {checkers.Count()} checkers led by {checker}.");
        }
    }

    [Benchmark]
    public bool IsInCheck() => _position.IsInCheck();

    public sealed record IsInCheckScenario(string Label, string Fen, PieceType Checker) : Scenario(Label);
}
