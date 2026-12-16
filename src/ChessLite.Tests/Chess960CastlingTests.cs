using ChessLite.Movement;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class Chess960CastlingTests
{
    private const string RightsFen = "1r2k1r1/8/8/4B3/8/8/8/1R2K1RR w - - 0 1";

    [Test]
    [Arguments("CastlingRookMoves", Square.g1, Square.g4, PieceType.WhiteRook, PieceType.None,
        CastlingRights.WhiteQueenside | CastlingRights.BlackKingside | CastlingRights.BlackQueenside)]
    [Arguments("OtherRookLeavesStandardSquare", Square.h1, Square.h4, PieceType.WhiteRook, PieceType.None,
        CastlingRights.WhiteKingside | CastlingRights.WhiteQueenside | CastlingRights.BlackKingside | CastlingRights.BlackQueenside)]
    [Arguments("KingMoves", Square.e1, Square.e2, PieceType.WhiteKing, PieceType.None,
        CastlingRights.BlackKingside | CastlingRights.BlackQueenside)]
    [Arguments("CastlingRookIsCaptured", Square.e5, Square.b8, PieceType.WhiteBishop, PieceType.BlackRook,
        CastlingRights.WhiteKingside | CastlingRights.WhiteQueenside | CastlingRights.BlackKingside)]
    [Arguments("CastlingRookCapturesCastlingRook", Square.g1, Square.g8, PieceType.WhiteRook, PieceType.BlackRook,
        CastlingRights.WhiteQueenside | CastlingRights.BlackQueenside)]
    public async Task MakeMoveUnchecked_MoveInChess960Layout_KeepsOnlyTheRightsItLeavesIntact(
        string _,
        Square from,
        Square to,
        PieceType piece,
        PieceType captured,
        CastlingRights expectedRights)
    {
        var original = Chess960.BuildPosition(RightsFen, Square.b1, Square.g1, Square.b8, Square.g8);
        var game = new Game(original);
        var move = captured == PieceType.None
            ? Move.CreateQuiet(from, to, piece)
            : Move.CreateCapture(from, to, piece, captured);

        game.MakeMoveUnchecked(move);

        await Assert.That(game.Position.CastlingRights).IsEqualTo(expectedRights);
        await AssertSameState(game.Position, game.Position.ToBuilder().BuildUnchecked());

        game.UndoMove();

        await AssertSameState(game.Position, original);
    }

    [Test]
    public async Task CastlingRooks_AfterCastlingRookMoves_ReportOnlyTheRooksThatCanStillCastle()
    {
        var game = new Game(Chess960.BuildPosition(RightsFen, Square.b1, Square.g1, Square.b8, Square.g8));

        game.MakeMoveUnchecked(Move.CreateQuiet(Square.g1, Square.g4, PieceType.WhiteRook));

        await Assert.That(game.Position.WhiteKingsideRook).IsEqualTo(Square.None);
        await Assert.That(game.Position.WhiteQueensideRook).IsEqualTo(Square.b1);
        await Assert.That(game.Position.BlackKingsideRook).IsEqualTo(Square.g8);
        await Assert.That(game.Position.BlackQueensideRook).IsEqualTo(Square.b8);
    }

    [Test]
    public async Task HasAnyLegalMove_WhenACastleIsTheOnlyLegalMove_ReturnsTrue()
    {
        var game = new Game(Chess960.BuildPosition("k4r2/8/8/8/8/7p/7P/6KR w - - 0 1", Square.h1));

        var legalMoves = game.Position.GetLegalMoves().ToArray();

        await Assert.That(legalMoves).IsEquivalentTo([Move.CreateCastle(Square.g1, Square.h1)]);
        await Assert.That(game.Position.HasAnyLegalMove()).IsTrue();
        await Assert.That(game.GetOutcome()).IsNull();
    }

    private static async Task AssertSameState(Position actual, Position expected)
    {
        foreach (var piece in Enum.GetValues<PieceType>())
        {
            if (piece != PieceType.None)
            {
                await Assert.That(actual.GetPieceBitboard(piece)).IsEqualTo(expected.GetPieceBitboard(piece));
            }
        }

        await Assert.That(actual.WhitePieces).IsEqualTo(expected.WhitePieces);
        await Assert.That(actual.BlackPieces).IsEqualTo(expected.BlackPieces);
        await Assert.That(actual.AllPieces).IsEqualTo(expected.AllPieces);
        for (var i = 0; i < 64; i++)
        {
            var square = (Square)i;
            await Assert.That(actual.PieceAt(square)).IsEqualTo(expected.PieceAt(square));
        }

        await Assert.That(actual.CastlingRights).IsEqualTo(expected.CastlingRights);
        await Assert.That(actual.WhiteKingsideRook).IsEqualTo(expected.WhiteKingsideRook);
        await Assert.That(actual.WhiteQueensideRook).IsEqualTo(expected.WhiteQueensideRook);
        await Assert.That(actual.BlackKingsideRook).IsEqualTo(expected.BlackKingsideRook);
        await Assert.That(actual.BlackQueensideRook).IsEqualTo(expected.BlackQueensideRook);
        await Assert.That(actual.ZobristHash).IsEqualTo(expected.ZobristHash);
        await Assert.That(actual.PawnKey).IsEqualTo(expected.PawnKey);
        await Assert.That(actual.SideToMove).IsEqualTo(expected.SideToMove);
        await Assert.That(actual.EnPassantTarget).IsEqualTo(expected.EnPassantTarget);
        await Assert.That(actual.HalfmoveClock).IsEqualTo(expected.HalfmoveClock);
        await Assert.That(actual.FullmoveNumber).IsEqualTo(expected.FullmoveNumber);
    }
}
