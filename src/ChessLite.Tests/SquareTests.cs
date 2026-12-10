using ChessLite.Primitives;

namespace ChessLite.Tests;

public class SquareTests
{
    [Test]
    [Arguments(Square.a1, true)]
    [Arguments(Square.e4, true)]
    [Arguments(Square.h8, true)]
    [Arguments(Square.None, false)]
    [Arguments((Square)64, false)]
    public async Task IsValid_AnySquare_ReturnsWhetherItIsOnTheBoard(Square square, bool expected)
    {
        await Assert.That(square.IsValid()).IsEqualTo(expected);
    }
}
