using ChessLite.Primitives;

namespace ChessLite.Tests;

public class BitboardTests
{
    [Test]
    public async Task SetSquares_WithSomeBitsAlreadySet_ReturnsTheUnion()
    {
        var board = Squares(Square.a1, Square.e4);

        var result = board.SetSquares(Squares(Square.e4, Square.h8));

        await Assert.That(result).IsEqualTo(Squares(Square.a1, Square.e4, Square.h8));
    }

    [Test]
    public async Task ClearSquares_WithSomeBitsNotSet_ClearsOnlyTheSetBits()
    {
        var board = Squares(Square.a1, Square.e4, Square.h8);

        var result = board.ClearSquares(Squares(Square.e4, Square.d5));

        await Assert.That(result).IsEqualTo(Squares(Square.a1, Square.h8));
    }

    [Test]
    public async Task MoveSquare_ToAnEmptySquare_ClearsTheSourceAndSetsTheDestination()
    {
        var board = Squares(Square.a1, Square.e2);

        var result = board.MoveSquare(Square.e2, Square.e4);

        await Assert.That(result).IsEqualTo(Squares(Square.a1, Square.e4));
    }

    [Test]
    public async Task MoveSquare_ToAnOccupiedSquare_LeavesOneBitOnTheDestination()
    {
        var board = Squares(Square.a1, Square.e2, Square.e4);

        var result = board.MoveSquare(Square.e2, Square.e4);

        await Assert.That(result).IsEqualTo(Squares(Square.a1, Square.e4));
    }

    [Test]
    [Arguments(new[] { Square.a1, Square.h8 }, new[] { Square.e4 }, true)]
    [Arguments(new[] { Square.a1, Square.e4 }, new[] { Square.e4, Square.h8 }, false)]
    [Arguments(new Square[0], new[] { Square.e4 }, true)]
    [Arguments(new Square[0], new Square[0], true)]
    public async Task DoesNotIntersect_TwoBitboards_ReturnsWhetherTheyShareNoSquare(Square[] left, Square[] right, bool expected)
    {
        var result = Squares(left).DoesNotIntersect(Squares(right));

        await Assert.That(result).IsEqualTo(expected);
    }

    [Test]
    [Arguments(new Square[0], "0000000000000000000000000000000000000000000000000000000000000000")]
    [Arguments(new[] { Square.a1 }, "0000000000000000000000000000000000000000000000000000000000000001")]
    [Arguments(new[] { Square.h8 }, "1000000000000000000000000000000000000000000000000000000000000000")]
    [Arguments(new[] { Square.a1, Square.b1, Square.h8 }, "1000000000000000000000000000000000000000000000000000000000000011")]
    public async Task ToString_AnyBitboard_WritesSixtyFourBitsWithH8First(Square[] squares, string expected)
    {
        var written = Squares(squares).ToString();

        await Assert.That(written).IsEqualTo(expected);
    }

    private static Bitboard Squares(params Square[] squares)
    {
        Bitboard board = 0;
        foreach (var square in squares)
        {
            board |= Bitboard.Mask(square);
        }

        return board;
    }
}
