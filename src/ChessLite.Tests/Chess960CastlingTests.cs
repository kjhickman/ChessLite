using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class Chess960CastlingTests
{
    private const string RightsFen = "1r2k1r1/8/8/4B3/8/8/8/1R2K1RR w - - 0 1";

    [Test]
    [Arguments("KingStaysLong", "4k3/p7/8/8/8/8/P7/R1K5 w - - 0 1", Square.c1, Square.a1, "4k3/p7/8/8/8/8/P7/2KR4 b - - 1 1")]
    [Arguments("KingStaysShort", "4k3/p7/8/8/8/8/P7/6KR w - - 0 1", Square.g1, Square.h1, "4k3/p7/8/8/8/8/P7/5RK1 b - - 1 1")]
    [Arguments("RookStaysShort", "4k3/p7/8/8/8/8/P7/4KR2 w - - 0 1", Square.e1, Square.f1, "4k3/p7/8/8/8/8/P7/5RK1 b - - 1 1")]
    [Arguments("RookStaysLong", "4k3/p7/8/8/8/8/P7/3RK3 w - - 0 1", Square.e1, Square.d1, "4k3/p7/8/8/8/8/P7/2KR4 b - - 1 1")]
    [Arguments("SwapShort", "4k3/p7/8/8/8/8/P7/5KR1 w - - 0 1", Square.f1, Square.g1, "4k3/p7/8/8/8/8/P7/5RK1 b - - 1 1")]
    [Arguments("SwapLong", "4k3/p7/8/8/8/8/P7/2RK4 w - - 0 1", Square.d1, Square.c1, "4k3/p7/8/8/8/8/P7/2KR4 b - - 1 1")]
    [Arguments("KingLandsOnRookSquare", "4k3/p7/8/8/8/8/P7/4K1R1 w - - 0 1", Square.e1, Square.g1, "4k3/p7/8/8/8/8/P7/5RK1 b - - 1 1")]
    [Arguments("RookLandsOnKingSquareShort", "4k3/p7/8/8/8/8/P7/5K1R w - - 0 1", Square.f1, Square.h1, "4k3/p7/8/8/8/8/P7/5RK1 b - - 1 1")]
    [Arguments("RookLandsOnKingSquareLong", "4k3/p7/8/8/8/8/P7/R2K4 w - - 0 1", Square.d1, Square.a1, "4k3/p7/8/8/8/8/P7/2KR4 b - - 1 1")]
    [Arguments("KingNextToCornerRook", "4k3/p7/8/8/8/8/P7/RK6 w - - 0 1", Square.b1, Square.a1, "4k3/p7/8/8/8/8/P7/2KR4 b - - 1 1")]
    [Arguments("BlackKingStaysLong", "r1k5/p7/8/8/8/8/P7/4K3 b - - 0 1", Square.c8, Square.a8, "2kr4/p7/8/8/8/8/P7/4K3 w - - 1 2")]
    [Arguments("BlackKingStaysShort", "6kr/p7/8/8/8/8/P7/4K3 b - - 0 1", Square.g8, Square.h8, "5rk1/p7/8/8/8/8/P7/4K3 w - - 1 2")]
    [Arguments("BlackRookStaysShort", "4kr2/p7/8/8/8/8/P7/4K3 b - - 0 1", Square.e8, Square.f8, "5rk1/p7/8/8/8/8/P7/4K3 w - - 1 2")]
    [Arguments("BlackRookStaysLong", "3rk3/p7/8/8/8/8/P7/4K3 b - - 0 1", Square.e8, Square.d8, "2kr4/p7/8/8/8/8/P7/4K3 w - - 1 2")]
    [Arguments("BlackSwapShort", "5kr1/p7/8/8/8/8/P7/4K3 b - - 0 1", Square.f8, Square.g8, "5rk1/p7/8/8/8/8/P7/4K3 w - - 1 2")]
    [Arguments("BlackSwapLong", "2rk4/p7/8/8/8/8/P7/4K3 b - - 0 1", Square.d8, Square.c8, "2kr4/p7/8/8/8/8/P7/4K3 w - - 1 2")]
    [Arguments("BlackKingLandsOnRookSquare", "4k1r1/p7/8/8/8/8/P7/4K3 b - - 0 1", Square.e8, Square.g8, "5rk1/p7/8/8/8/8/P7/4K3 w - - 1 2")]
    [Arguments("BlackRookLandsOnKingSquareShort", "5k1r/p7/8/8/8/8/P7/4K3 b - - 0 1", Square.f8, Square.h8, "5rk1/p7/8/8/8/8/P7/4K3 w - - 1 2")]
    [Arguments("BlackRookLandsOnKingSquareLong", "r2k4/p7/8/8/8/8/P7/4K3 b - - 0 1", Square.d8, Square.a8, "2kr4/p7/8/8/8/8/P7/4K3 w - - 1 2")]
    [Arguments("BlackKingNextToCornerRook", "rk6/p7/8/8/8/8/P7/4K3 b - - 0 1", Square.b8, Square.a8, "2kr4/p7/8/8/8/8/P7/4K3 w - - 1 2")]
    public async Task MakeMoveUnchecked_OverlappingCastle_MatchesPositionBuiltFromScratchAndUndoRestoresIt(
        string _,
        string fen,
        Square king,
        Square rook,
        string expectedFen)
    {
        var original = Chess960.BuildPosition(fen, rook);
        var game = new Game(original);

        game.MakeMoveUnchecked(Move.CreateCastle(king, rook));

        await Assert.That(Fen.Format(game.Position)).IsEqualTo(expectedFen);
        await AssertSameState(game.Position, Fen.Parse(expectedFen));

        game.UndoMove();

        await AssertSameState(game.Position, original);
    }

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
        await AssertSameState(game.Position, game.Position.ToSetup().BuildUnchecked());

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
        await Assert.That(actual.WhiteToMove).IsEqualTo(expected.WhiteToMove);
        await Assert.That(actual.EnPassantTarget).IsEqualTo(expected.EnPassantTarget);
        await Assert.That(actual.HalfmoveClock).IsEqualTo(expected.HalfmoveClock);
        await Assert.That(actual.FullmoveNumber).IsEqualTo(expected.FullmoveNumber);
    }
}
