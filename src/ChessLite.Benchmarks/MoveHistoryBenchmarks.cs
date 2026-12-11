using BenchmarkDotNet.Attributes;
using ChessLite.Movement;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class MoveHistoryBenchmarks
{
    public static IEnumerable<MoveHistoryScenario> MoveHistoryScenarios =>
    [
        new MoveHistoryScenario("TenMoves", 10),
        new MoveHistoryScenario("FiftyMoves", 50),
        new MoveHistoryScenario("HundredMoves", 100),
    ];

    [ParamsSource(nameof(MoveHistoryScenarios))]
    public MoveHistoryScenario HistoryScenario { get; set; } = null!;

    private Game _game = null!;

    [GlobalSetup]
    public void Setup()
    {
        _game = new Game();
        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];

        for (var i = 0; i < HistoryScenario.MoveCount; i++)
        {
            var moveCount = _game.WriteLegalMoves(moves);
            if (moveCount > 0)
            {
                _game.MakeMoveUnchecked(moves[0]);
            }
            else
            {
                break;
            }
        }
    }

    [Benchmark]
    public Move[] GetMoveHistory()
    {
        return _game.GetMoveHistory().ToArray();
    }

    public sealed record MoveHistoryScenario(string Label, int MoveCount) : Scenario(Label);
}
