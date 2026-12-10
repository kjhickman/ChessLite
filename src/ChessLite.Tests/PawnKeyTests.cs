using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.State;

namespace ChessLite.Tests;

public class PawnKeyTests
{
    private sealed class TreeWalk(Game game)
    {
        public long Leaves { get; private set; }
        public string? Failure { get; private set; }

        public void Walk(int depth)
        {
            if (depth == 0)
            {
                Leaves++;
                return;
            }

            Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
            var moveCount = game.WriteLegalMoves(moves);
            var fen = Fen.Format(game.Position);
            for (var i = 0; i < moveCount && Failure is null; i++)
            {
                game.MakeMoveUnchecked(moves[i]);
                Check(moves[i], "make", fen);
                Walk(depth - 1);
                game.UndoMove();
                Check(moves[i], "undo", fen);
            }
        }

        private void Check(Move move, string step, string fen)
        {
            var position = game.Position;
            var expected = Zobrist.ComputePawnKey(position);
            if (Failure is null && position.PawnKey != expected)
            {
                Failure = $"PawnKey {position.PawnKey:X16} != {expected:X16} after {step} of {move} from {fen}";
            }
        }
    }

    [Test]
    [Arguments(KnownFens.Initial, 4, 197281)]
    [Arguments(KnownFens.Kiwipete, 3, 97862)]
    [Arguments(KnownFens.CpwPosition3, 5, 674624)]
    [Arguments(KnownFens.CpwPosition4, 4, 422333)]
    [Arguments(KnownFens.CpwPosition5, 3, 62379)]
    public async Task PawnKey_AfterEveryMakeAndUndoInPerftTree_MatchesComputedKey(string fen, int depth, long expectedLeaves)
    {
        var walk = new TreeWalk(new Game(Fen.Parse(fen)));

        walk.Walk(depth);

        await Assert.That(walk.Failure).IsNull();
        await Assert.That(walk.Leaves).IsEqualTo(expectedLeaves);
    }

    [Test]
    public async Task PawnKey_SamePawnsDifferentPieces_IsEqual()
    {
        var first = Fen.Parse("rnbqkbnr/pp1ppppp/8/2p5/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2");
        var second = Fen.Parse("4k3/pp1ppppp/8/2p5/4P3/8/PPPP1PPP/R3K2R b KQ - 7 30");

        await Assert.That(second.ZobristHash).IsNotEqualTo(first.ZobristHash);
        await Assert.That(second.PawnKey).IsEqualTo(first.PawnKey);
    }

    [Test]
    public async Task PawnKey_DifferentPawns_IsNotEqual()
    {
        var first = Fen.Parse("rnbqkbnr/pp1ppppp/8/2p5/4P3/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2");
        var second = Fen.Parse("rnbqkbnr/pp1ppppp/8/2p5/3P4/8/PPPP1PPP/RNBQKBNR w KQkq - 0 2");

        await Assert.That(second.PawnKey).IsNotEqualTo(first.PawnKey);
    }

    [Test]
    public async Task PawnKey_StartingPosition_MatchesComputedKey()
    {
        var position = new Position();

        await Assert.That(position.PawnKey).IsNotEqualTo(0UL);
        await Assert.That(position.PawnKey).IsEqualTo(Zobrist.ComputePawnKey(position));
    }

    [Test]
    public async Task MakeNullMove_WithPawnsOnBoard_LeavesPawnKeyUnchangedAndUndoRestoresIt()
    {
        var game = new Game(Fen.Parse("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3"));
        var before = game.Position.PawnKey;

        game.MakeNullMove();
        await Assert.That(game.Position.PawnKey).IsEqualTo(before);

        game.UndoMove();
        await Assert.That(game.Position.PawnKey).IsEqualTo(before);
    }

    [Test]
    public async Task PositionClone_AfterPawnCapture_CarriesPawnKey()
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        game.MakeUciMove("d7d5");
        game.MakeUciMove("e4d5");

        var clone = game.Position.Clone();

        await Assert.That(clone.PawnKey).IsEqualTo(game.Position.PawnKey);
        await Assert.That(clone.PawnKey).IsEqualTo(Zobrist.ComputePawnKey(clone));
    }

    [Test]
    public async Task GameClone_AfterPawnCapture_CarriesPawnKeyThroughUndo()
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        game.MakeUciMove("d7d5");
        game.MakeUciMove("e4d5");

        var clone = game.Clone();
        await Assert.That(clone.Position.PawnKey).IsEqualTo(game.Position.PawnKey);

        clone.UndoMove();
        await Assert.That(clone.Position.PawnKey).IsEqualTo(Zobrist.ComputePawnKey(clone.Position));
        await Assert.That(game.Position.PawnKey).IsEqualTo(Zobrist.ComputePawnKey(game.Position));
    }
}
