using ChessLite.Parsing;
using TUnit.Assertions.Enums;

namespace ChessLite.Tests;

public class Perft
{
    [Test]
    [MethodDataSource(typeof(PerftCase), nameof(PerftCase.All))]
    public async Task Count_ReferencePosition_MatchesReferenceCounts(PerftCase reference)
    {
        var position = Fen.Parse(reference.Fen);
        var reparsed = Fen.Parse(Fen.Format(position));
        var game = new Game(position);

        var nodeCounts = reference.NodeCounts.Select(count => (count.Depth, ChessLite.Perft.Count(game, count.Depth))).ToArray();

        await Assert.That(Chess960Setup.StateOf(reparsed)).IsEqualTo(Chess960Setup.StateOf(position));
        await Assert.That(nodeCounts).IsEquivalentTo(reference.NodeCounts, CollectionOrdering.Matching);
    }
}
