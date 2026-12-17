using ChessLite.Parsing;
using TUnit.Assertions.Enums;

namespace ChessLite.Tests;

public class PerftTests
{
    [Test]
    [Arguments(KnownFens.Initial, 0, 1L)]
    [Arguments(KnownFens.Initial, 5, 4_865_609L)]
    [Arguments(KnownFens.Kiwipete, 4, 4_085_603L)]
    public async Task Count_ReferencePosition_ReturnsReferenceCount(string fen, int depth, long expected)
    {
        var game = new Game(Fen.Parse(fen));

        await Assert.That(ChessLite.Perft.Count(game, depth)).IsEqualTo(expected);
    }

    [Test]
    [Arguments(KnownFens.Initial, 1)]
    [Arguments(KnownFens.Initial, 3)]
    [Arguments(KnownFens.Kiwipete, 3)]
    public async Task Divide_ReferencePosition_WritesEachLegalMoveWithNodesSummingToCount(string fen, int depth)
    {
        var game = new Game(Fen.Parse(fen));
        var results = new (Move Move, long Nodes)[Move.MaxLegalMoves];

        var written = ChessLite.Perft.Divide(game, depth, results);

        var divided = results[..written];
        await Assert.That(divided.Select(entry => entry.Move)).IsEquivalentTo(game.Position.GetLegalMoves(), CollectionOrdering.Matching);
        await Assert.That(divided.Sum(entry => entry.Nodes)).IsEqualTo(ChessLite.Perft.Count(game, depth));
    }

    [Test]
    public async Task Divide_StartingPositionDepth2_GivesEachRootMoveTwentyReplies()
    {
        var game = new Game();
        var results = new (Move Move, long Nodes)[Move.MaxLegalMoves];

        var written = ChessLite.Perft.Divide(game, 2, results);

        await Assert.That(written).IsEqualTo(20);
        await Assert.That(results[..written].Select(entry => entry.Nodes)).IsEquivalentTo(Enumerable.Repeat(20L, 20));
    }

    [Test]
    public async Task CountAndDivide_GameWithHistory_LeavePositionAndHistoryUnchanged()
    {
        var game = new Game(Fen.Parse(KnownFens.Kiwipete));
        game.MakeUciMove("e1g1");
        game.MakeNullMove();
        var fen = Fen.Format(game);
        var history = game.GetMoveHistory().ToArray();

        ChessLite.Perft.Count(game, 3);
        ChessLite.Perft.Divide(game, 3, new (Move Move, long Nodes)[Move.MaxLegalMoves]);

        await Assert.That(Fen.Format(game)).IsEqualTo(fen);
        await Assert.That(game.GetMoveHistory()).IsEquivalentTo(history, CollectionOrdering.Matching);
        await Assert.That(game.MoveCount).IsEqualTo(2);
        await Assert.That(game.LastMove).IsEqualTo(Move.NullMove);
    }

    [Test]
    public async Task CountAndDivide_FreshGame_DoNotAllocate()
    {
        var game = new Game(Fen.Parse(KnownFens.Kiwipete));
        var results = new (Move Move, long Nodes)[Move.MaxLegalMoves];

        var countBytes = Allocations.FewestBytesPerRun(1, () => ChessLite.Perft.Count(game, 2));
        var divideBytes = Allocations.FewestBytesPerRun(1, () => ChessLite.Perft.Divide(game, 2, results));

        await Assert.That(countBytes).IsEqualTo(0);
        await Assert.That(divideBytes).IsEqualTo(0);
    }

    [Test]
    public async Task Divide_WhenSpanIsTooShort_ThrowsWithoutWriting()
    {
        var game = new Game();
        var results = new (Move Move, long Nodes)[20];

        var exception = Assert.Throws<ArgumentException>(() => ChessLite.Perft.Divide(game, 2, results.AsSpan(0, 19)));

        await Assert.That(exception.ParamName).IsEqualTo("results");
        await Assert.That(results).IsEquivalentTo(new (Move Move, long Nodes)[20]);
    }

    [Test]
    public async Task CountAndDivide_InvalidDepth_ThrowArgumentOutOfRange()
    {
        var game = new Game();

        var negativeCount = Assert.Throws<ArgumentOutOfRangeException>(() => ChessLite.Perft.Count(game, -1));
        var zeroDivide = Assert.Throws<ArgumentOutOfRangeException>(
            () => ChessLite.Perft.Divide(game, 0, new (Move Move, long Nodes)[Move.MaxLegalMoves]));

        await Assert.That(negativeCount.ParamName).IsEqualTo("depth");
        await Assert.That(zeroDivide.ParamName).IsEqualTo("depth");
    }
}
