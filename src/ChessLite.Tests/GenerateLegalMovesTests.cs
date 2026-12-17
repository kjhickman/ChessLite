using ChessLite.Parsing;
using TUnit.Assertions.Enums;

namespace ChessLite.Tests;

public class GenerateLegalMovesTests
{
    [Test]
    public async Task GenerateLegalMoves_InitialPosition_Returns20Moves()
    {
        var position = new Position();

        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        var moveCount = MoveGeneration.GenerateLegalMoves(position, moves);

        await Assert.That(moveCount).IsEqualTo(20);
    }

    [Test]
    public async Task GenerateLegalMoves_PetrovicPosition_Returns218Moves()
    {
        var position = Fen.Parse("R6R/3Q4/1Q4Q1/4Q3/2Q4Q/Q4Q2/pp1Q4/kBNN1KB1 w - - 0 1");

        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        var moveCount = MoveGeneration.GenerateLegalMoves(position, moves);

        await Assert.That(moveCount).IsEqualTo(218);
    }

    [Test]
    public async Task GenerateLegalMoves_WhenCastlingWouldBeIntoCheck_CannotCastle()
    {
        var position = Fen.Parse("r1bqk2r/ppp2ppp/2np1n2/2b1p3/2B1PP2/2N2N2/PPPP2PP/R1BQK2R w KQkq - 2 6");

        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        var moveCount = MoveGeneration.GenerateLegalMoves(position, moves);
        var movesArray = moves[..moveCount].ToArray();

        await Assert.That(moveCount).IsEqualTo(37);
        await Assert.That(movesArray).DoesNotContain(x => x.SpecialMoveType == SpecialMoveType.LongCastle);
    }

    [Test]
    public async Task GenerateLegalMoves_WhenInCheckAsWhite_CannotCastle()
    {
        var position = Fen.Parse("r1bqkbnr/pppp1ppp/8/4p3/2B1P3/3P1N2/PPn2PPP/RNBQK2R w KQkq - 0 5");

        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        var moveCount = MoveGeneration.GenerateLegalMoves(position, moves);
        var movesArray = moves[..moveCount].ToArray();

        await Assert.That(moveCount).IsEqualTo(4);
        await Assert.That(movesArray).DoesNotContain(x => x.SpecialMoveType == SpecialMoveType.ShortCastle);
    }

    [Test]
    public async Task GenerateLegalMoves_WhenPieceIsPinned_PieceCannotMove()
    {
        var position = Fen.Parse("r1bqk1nr/pppp1ppp/2n5/4p3/1b2P3/2NP4/PPP2PPP/R1BQKBNR w KQkq - 3 4");

        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        var moveCount = MoveGeneration.GenerateLegalMoves(position, moves);
        var movesArray = moves[..moveCount].ToArray();

        await Assert.That(movesArray).DoesNotContain(x => x.From == Square.c3);
    }

    [Test]
    public async Task GenerateLegalMoves_WhenEnPassantAvailable_FindsEnPassantMove()
    {
        var position = Fen.Parse("4k3/8/8/3Pp3/8/8/8/4K3 w - e6 0 1");

        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        var moveCount = MoveGeneration.GenerateLegalMoves(position, moves);
        var movesArray = moves[..moveCount].ToArray();

        await Assert.That(moveCount).IsEqualTo(7);
        await Assert.That(movesArray).Contains(x => x.SpecialMoveType == SpecialMoveType.EnPassant);
    }

    private static readonly Move Sentinel = Move.CreateCapture(Square.h8, Square.h8, PieceType.BlackKing, PieceType.WhiteKing);

    [Test]
    [Arguments(KnownFens.Initial)]
    [Arguments(KnownFens.Kiwipete)]
    [Arguments("1n2k3/P7/8/8/8/8/8/4K3 w - - 0 1")]
    [Arguments("r1r1k3/1P6/8/8/8/8/8/4K3 w - - 0 1")]
    [Arguments("4k3/8/8/3Pp3/8/8/8/4K3 w - e6 0 1")]
    [Arguments("4k3/8/8/8/4r3/3n4/8/4K3 w - - 0 1")]
    [Arguments("4k3/8/8/8/8/8/8/R3K2R w KQ - 0 1")]
    [Arguments("R6R/3Q4/1Q4Q1/4Q3/2Q4Q/Q4Q2/pp1Q4/kBNN1KB1 w - - 0 1")]
    public async Task WriteLegalMoves_WhenSpanIsTooShort_ThrowsWithoutWritingPastEnd(string fen)
    {
        var game = new Game(Fen.Parse(fen));
        var reference = new Move[Move.MaxLegalMoves];
        var fullCount = game.Position.WriteLegalMoves(reference);

        await AssertTooShortSpanThrows(game.Position.WriteLegalMoves);

        var buffer = new Move[fullCount + 16];
        Array.Fill(buffer, Sentinel);
        var exactCount = game.Position.WriteLegalMoves(buffer.AsSpan(0, fullCount));

        await Assert.That(exactCount).IsEqualTo(fullCount);
        await Assert.That(buffer[..fullCount]).IsEquivalentTo(reference[..fullCount], CollectionOrdering.Matching);
        await AssertUntouchedFrom(buffer, fullCount);
    }

    [Test]
    public async Task GenerateLegalMoves_WhenUncheckedPositionExceeds218Moves_ThrowsWithoutWritingPastEnd()
    {
        var position = Fen.ParseBuilder("R6R/3Q4/1Q4Q1/4Q3/2Q4Q/Q4Q2/3Q4/kBNN1KB1 w - - 0 1").BuildUnchecked();
        var buffer = new Move[MoveGeneration.MaxPseudoLegalMoves + 16];
        Array.Fill(buffer, Sentinel);

        var exception = Assert.Throws<ArgumentException>(
            () => MoveGeneration.GenerateLegalMoves(position, buffer.AsSpan(0, Move.MaxLegalMoves)));

        await Assert.That(exception.ParamName).IsEqualTo("moves");
        await AssertUntouchedFrom(buffer, Move.MaxLegalMoves);
    }

    [Test]
    public async Task WriteLegalMoves_WhenPositionHasNoLegalMovesAndSpanIsEmpty_ReturnsZero()
    {
        var game = new Game(Fen.Parse("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1"));

        var count = game.Position.WriteLegalMoves(Span<Move>.Empty);

        await Assert.That(count).IsEqualTo(0);
    }

    [Test]
    public async Task WriteLegalFilteredMoves_WhenSpanIsTooShort_ThrowsWithoutWritingPastEnd()
    {
        var game = new Game(Fen.Parse("r3k2r/p1ppqPb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/1PPBBPPP/R3K2R w KQkq - 0 1"));

        await AssertTooShortSpanThrows(game.Position.WriteLegalCaptures);
        await AssertTooShortSpanThrows(game.Position.WriteLegalTacticalMoves);
        await AssertTooShortSpanThrows(game.Position.WriteLegalQuietMoves);
        await AssertTooShortSpanThrows(moves => game.Position.WriteLegalMovesFrom(Square.e5, moves));
    }

    private delegate int MoveWriterAction(Span<Move> moves);

    private static async Task AssertTooShortSpanThrows(MoveWriterAction writeMoves)
    {
        var reference = new Move[Move.MaxLegalMoves];
        var fullCount = writeMoves(reference);
        var buffer = new Move[fullCount + 16];

        for (var sliceLength = 0; sliceLength < fullCount; sliceLength++)
        {
            Array.Fill(buffer, Sentinel);
            var exception = Assert.Throws<ArgumentException>(() => writeMoves(buffer.AsSpan(0, sliceLength)));

            await Assert.That(exception.ParamName).IsEqualTo("moves");
            await AssertUntouchedFrom(buffer, sliceLength);
        }
    }

    private static async Task AssertUntouchedFrom(Move[] buffer, int start)
    {
        await Assert.That(buffer[start..]).IsEquivalentTo(Enumerable.Repeat(Sentinel, buffer.Length - start).ToArray(), CollectionOrdering.Matching);
    }
}
