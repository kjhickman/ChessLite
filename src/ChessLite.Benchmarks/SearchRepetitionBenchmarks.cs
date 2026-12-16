using BenchmarkDotNet.Attributes;
using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class SearchRepetitionBenchmarks
{
    private const string KnightsFen = "4k1n1/8/8/8/8/8/8/1N2K3 w - - 0 1";
    private const string OpenFen = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w - - 0 1";

    public static IEnumerable<RepetitionScenario> RepetitionScenarios =>
    [
        new RepetitionScenario("Hit", KnightsFen, ReversiblePlies: 8, PlyFromRoot: 8, IsRepetition: true),
        new RepetitionScenario("Miss20", OpenFen, ReversiblePlies: 20, PlyFromRoot: 8, IsRepetition: false),
        new RepetitionScenario("Miss100", OpenFen, ReversiblePlies: 100, PlyFromRoot: 8, IsRepetition: false),
    ];

    [ParamsSource(nameof(RepetitionScenarios))]
    public RepetitionScenario Scenario { get; set; } = null!;

    private Game _game = null!;

    [GlobalSetup]
    public void Setup()
    {
        _game = new Game(Fen.Parse(Scenario.Fen));

        if (Scenario.IsRepetition)
        {
            ShuffleKnights(_game, Scenario.ReversiblePlies);
        }
        else
        {
            PlayDistinctReversiblePlies(_game, Scenario.ReversiblePlies);
        }

        if (_game.Position.HalfmoveClock != Scenario.ReversiblePlies)
        {
            throw new InvalidOperationException(
                $"{Scenario.Label}: repetition window is {_game.Position.HalfmoveClock} plies, expected {Scenario.ReversiblePlies}.");
        }

        if (_game.IsSearchRepetition(Scenario.PlyFromRoot) != Scenario.IsRepetition)
        {
            throw new InvalidOperationException($"{Scenario.Label}: IsSearchRepetition should return {Scenario.IsRepetition}.");
        }
    }

    [Benchmark]
    public bool IsSearchRepetition()
    {
        return _game.IsSearchRepetition(Scenario.PlyFromRoot);
    }

    private static void ShuffleKnights(Game game, int plies)
    {
        var cycle = new[]
        {
            Move.CreateQuiet(Square.b1, Square.d2, PieceType.WhiteKnight),
            Move.CreateQuiet(Square.g8, Square.f6, PieceType.BlackKnight),
            Move.CreateQuiet(Square.d2, Square.b1, PieceType.WhiteKnight),
            Move.CreateQuiet(Square.f6, Square.g8, PieceType.BlackKnight),
        };

        for (var ply = 0; ply < plies; ply++)
        {
            game.MakeMoveUnchecked(cycle[ply % cycle.Length]);
        }
    }

    private static void PlayDistinctReversiblePlies(Game game, int plies)
    {
        var seen = new HashSet<ulong> { game.Position.ZobristHash };
        var moves = new Move[Move.MaxLegalMoves];

        for (var ply = 0; ply < plies; ply++)
        {
            var count = game.Position.WriteLegalMoves(moves);
            var played = false;
            foreach (var move in moves.AsSpan(0, count))
            {
                if (move.IsCapture || move.PieceType is PieceType.WhitePawn or PieceType.BlackPawn)
                {
                    continue;
                }

                game.MakeMoveUnchecked(move);
                if (seen.Add(game.Position.ZobristHash))
                {
                    played = true;
                    break;
                }

                game.UndoMove();
            }

            if (!played)
            {
                throw new InvalidOperationException($"No reversible move reaches a new position at ply {ply}.");
            }
        }
    }

    public sealed record RepetitionScenario(string Label, string Fen, int ReversiblePlies, int PlyFromRoot, bool IsRepetition)
        : Scenario(Label);
}
