using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class MakeMoveBenchmarks
{
    private const string Kiwipete = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1";

    public static IEnumerable<MakeMoveScenario> MakeMoveScenarios =>
    [
        new MakeMoveScenario("Quiet", Kiwipete, "e2d3", MoveKind.Quiet),
        new MakeMoveScenario("Capture", Kiwipete, "e5f7", MoveKind.Capture),
        new MakeMoveScenario("Castle", Kiwipete, "e1g1", MoveKind.Castle),
        new MakeMoveScenario("EnPassant", "8/8/8/3pP3/8/8/8/4K2k w - d6 0 1", "e5d6", MoveKind.EnPassant),
        new MakeMoveScenario("Promotion", "8/P6k/8/8/8/8/6Kp/8 w - - 0 1", "a7a8q", MoveKind.Promotion),
        new MakeMoveScenario("DoublePushNoCandidatePawn", "7k/3p4/8/8/8/8/8/7K b - - 0 1", "d7d5", MoveKind.DoublePawnPush),
        new MakeMoveScenario("DoublePushLegalCandidate", "7k/3p4/8/4P3/8/8/8/7K b - - 0 1", "d7d5", MoveKind.DoublePawnPush),
        new MakeMoveScenario("DoublePushPinnedCandidate", "7k/5p2/8/r5PK/8/8/8/8 b - - 0 1", "f7f5", MoveKind.DoublePawnPush),
    ];

    [ParamsSource(nameof(MakeMoveScenarios))]
    public MakeMoveScenario Scenario { get; set; } = null!;

    private Game _game = null!;
    private Move _move;

    [GlobalSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse(Scenario.Fen));

        if (!_game.Position.TryParseUciMove(Scenario.UciMove, out _move))
        {
            throw new InvalidOperationException($"{Scenario.Label}: {Scenario.UciMove} is not legal.");
        }

        var kind = KindOf(_move);
        if (kind != Scenario.Kind)
        {
            throw new InvalidOperationException($"{Scenario.Label}: {Scenario.UciMove} is a {kind} move, expected {Scenario.Kind}.");
        }
    }

    [Benchmark]
    public ulong MakeMoveUncheckedAndUndo()
    {
        _game.MakeMoveUnchecked(_move);
        var hash = _game.Position.ZobristHash;
        _game.UndoMove();
        return hash;
    }

    [Benchmark]
    public int MakeMoveUncheckedAndUndoWithDelta()
    {
        _game.MakeMoveUnchecked(_move);
        var makeDelta = MoveDelta.From(_move);
        var checksum = Sum(makeDelta.Removed) + Sum(makeDelta.Added);
        var undoDelta = MoveDelta.From(_move).Reverse();
        _game.UndoMove();
        return checksum + Sum(undoDelta.Removed) + Sum(undoDelta.Added);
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

    private static MoveKind KindOf(Move move) => move switch
    {
        { SpecialMoveType: SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle } => MoveKind.Castle,
        { SpecialMoveType: SpecialMoveType.EnPassant } => MoveKind.EnPassant,
        { SpecialMoveType: SpecialMoveType.DoublePawnPush } => MoveKind.DoublePawnPush,
        { PromotedPieceType: not PromotedPieceType.None } => MoveKind.Promotion,
        { IsCapture: true } => MoveKind.Capture,
        _ => MoveKind.Quiet,
    };

    public enum MoveKind
    {
        Quiet,
        Capture,
        Castle,
        EnPassant,
        Promotion,
        DoublePawnPush,
    }

    public sealed record MakeMoveScenario(string Label, string Fen, string UciMove, MoveKind Kind) : Scenario(Label);
}
