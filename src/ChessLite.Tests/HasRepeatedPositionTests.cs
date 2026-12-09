using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class HasRepeatedPositionTests
{
    private const string RepetitionFen = "4k1n1/8/8/8/8/8/8/1N2K3 w - - 0 1";
    private const int RandomGameCount = 50;
    private const int RandomGameMinPlies = 60;
    private const int RandomGameMaxPlies = 120;

    [Test]
    public async Task HasRepeatedPosition_WhenGameHasNoMoves_ReturnsFalse()
    {
        var game = new Game(Fen.Parse(RepetitionFen));

        await Assert.That(game.HasRepeatedPosition()).IsFalse();
    }

    [Test]
    public async Task HasRepeatedPosition_WhenKnightsReturnHome_ReturnsTrue()
    {
        var game = PlayFromStart("g1f3", "g8f6", "f3g1", "f6g8");

        await Assert.That(game.HasRepeatedPosition()).IsTrue();
    }

    [Test]
    public async Task HasRepeatedPosition_WhenReversibleMoveFollowsRepetition_ReturnsTrue()
    {
        var game = PlayFromStart("g1f3", "g8f6", "f3g1", "f6g8", "b1c3");

        await Assert.That(game.HasRepeatedPosition()).IsTrue();
    }

    [Test]
    public async Task HasRepeatedPosition_WhenPawnMoveFollowsRepetition_ReturnsFalse()
    {
        var game = PlayFromStart("g1f3", "g8f6", "f3g1", "f6g8", "e2e4");

        await Assert.That(game.HasRepeatedPosition()).IsFalse();
    }

    [Test]
    public async Task HasRepeatedPosition_WhenOccurrencesStraddleNullMove_ReturnsFalse()
    {
        var game = new Game(Fen.Parse(RepetitionFen));
        game.MakeNullMove();
        foreach (var uciMove in new[] { "g8f6", "e1d1", "f6g8", "d1d2", "g8f6", "d2e1", "f6g8" })
        {
            game.MakeUciMove(uciMove);
        }

        await Assert.That(game.Position.ZobristHash).IsEqualTo(Fen.Parse(RepetitionFen).ZobristHash);
        await Assert.That(game.HasRepeatedPosition()).IsFalse();
    }

    [Test]
    public async Task HasRepeatedPosition_OnStartPerftTreeToDepthFour_AgreesWithUndoWalk()
    {
        var game = new Game();
        var mismatches = new List<string>();
        var repeated = 0;

        var nodes = CompareTree(game, depth: 4, mismatches, ref repeated);

        await Assert.That(mismatches).IsEmpty();
        await Assert.That(nodes).IsEqualTo(206_604);
        await Assert.That(repeated).IsGreaterThan(0);
    }

    [Test]
    public async Task HasRepeatedPosition_OnSeededRandomGames_AgreesWithUndoWalk()
    {
        var random = new Random(27);
        var mismatches = new List<string>();
        var games = 0;
        var positions = 0;
        var repeated = 0;

        while (games < RandomGameCount)
        {
            var game = PlayRandomGame(random);
            var plies = game.GetMoveHistory().Count();
            if (plies < RandomGameMinPlies)
            {
                continue;
            }

            games++;
            for (var ply = plies; ply >= 0; ply--)
            {
                positions++;
                var expected = HasRepeatedSinceLastIrreversibleMove(game);
                if (expected)
                {
                    repeated++;
                }
                if (game.HasRepeatedPosition() != expected)
                {
                    mismatches.Add($"game {games} ply {ply}: {Fen.Format(game)}");
                }
                if (ply > 0)
                {
                    game.UndoMove();
                }
            }
        }

        await Assert.That(mismatches).IsEmpty();
        await Assert.That(positions).IsGreaterThan(RandomGameCount * RandomGameMinPlies);
        await Assert.That(repeated).IsGreaterThan(0);
    }

    [Test]
    public async Task HasRepeatedPosition_RepeatedQueriesDoNotAllocate()
    {
        var game = new Game(historyCapacity: 8);
        foreach (var uciMove in new[] { "g1f3", "g8f6", "f3g1", "f6g8", "b1c3" })
        {
            game.MakeUciMove(uciMove);
        }
        _ = game.HasRepeatedPosition();

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            _ = game.HasRepeatedPosition();
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsEqualTo(0);
    }

    private static Game PlayFromStart(params string[] uciMoves)
    {
        var game = new Game();
        foreach (var uciMove in uciMoves)
        {
            game.MakeUciMove(uciMove);
        }

        return game;
    }

    private static int CompareTree(Game game, int depth, List<string> mismatches, ref int repeated)
    {
        var expected = HasRepeatedSinceLastIrreversibleMove(game);
        if (expected)
        {
            repeated++;
        }
        if (game.HasRepeatedPosition() != expected)
        {
            mismatches.Add(string.Join(' ', game.GetMoveHistory()));
        }

        if (depth == 0)
        {
            return 1;
        }

        Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var count = game.WriteLegalMoves(moves);
        var nodes = 1;
        for (var i = 0; i < count; i++)
        {
            game.MakeMoveUnchecked(moves[i]);
            nodes += CompareTree(game, depth - 1, mismatches, ref repeated);
            game.UndoMove();
        }

        return nodes;
    }

    private static Game PlayRandomGame(Random random)
    {
        var game = new Game();
        Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        Span<Move> reversible = stackalloc Move[MoveGeneration.MaxLegalMoves];

        for (var ply = 0; ply < RandomGameMaxPlies; ply++)
        {
            var count = game.WriteLegalMoves(moves);
            if (count == 0)
            {
                break;
            }

            var reversibleCount = 0;
            for (var i = 0; i < count; i++)
            {
                if (!moves[i].IsCapture
                    && moves[i].PieceType is not (PieceType.WhitePawn or PieceType.BlackPawn))
                {
                    reversible[reversibleCount++] = moves[i];
                }
            }

            var preferReversible = reversibleCount > 0 && random.Next(4) != 0;
            var move = preferReversible
                ? reversible[random.Next(reversibleCount)]
                : moves[random.Next(count)];
            game.MakeMoveUnchecked(move);
        }

        return game;
    }

    private static bool HasRepeatedSinceLastIrreversibleMove(Game root)
    {
        var history = root.Clone();
        var movesPlayed = history.GetMoveHistory().Count();
        while (true)
        {
            if (history.GetRepetitionCount() > 1)
            {
                return true;
            }

            if (history.Position.HalfmoveClock == 0 || movesPlayed-- == 0)
            {
                return false;
            }

            history.UndoMove();
        }
    }
}
