using ChessLite.Movement;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class Chess960GenerationTests
{
    [Test]
    public async Task HasAnyLegalMove_WhenACastleIsTheOnlyLegalMove_ReturnsTrue()
    {
        var game = new Game(Chess960.BuildPosition("k4r2/8/8/8/8/7p/7P/6KR w - - 0 1", Square.h1));

        var legalMoves = game.GetLegalMoves().ToArray();

        await Assert.That(legalMoves).IsEquivalentTo([Move.CreateCastle(Square.g1, Square.h1)]);
        await Assert.That(game.HasAnyLegalMove()).IsTrue();
        await Assert.That(game.GetOutcome()).IsNull();
    }
}
