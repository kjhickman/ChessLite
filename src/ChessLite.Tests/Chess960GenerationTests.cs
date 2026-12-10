using ChessLite.Movement;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class Chess960GenerationTests
{
    [Test]
    [Arguments("KingStaysLong", "4k3/8/8/8/8/8/8/R1K5 w - - 0 1", "a1", "a1")]
    [Arguments("KingStaysShort", "4k3/8/8/8/8/8/8/6KR w - - 0 1", "h1", "h1")]
    [Arguments("RookStaysShort", "4k3/8/8/8/8/8/8/4KR2 w - - 0 1", "f1", "f1")]
    [Arguments("RookStaysLong", "4k3/8/8/8/8/8/8/3RK3 w - - 0 1", "d1", "d1")]
    [Arguments("SwapShort", "4k3/8/8/8/8/8/8/5KR1 w - - 0 1", "g1", "g1")]
    [Arguments("SwapLong", "4k3/8/8/8/8/8/8/2RK4 w - - 0 1", "c1", "c1")]
    [Arguments("KingLandsOnRookSquare", "4k3/8/8/8/8/8/8/4K1R1 w - - 0 1", "g1", "g1")]
    [Arguments("KingOnB1LongWithRookOnA1", "4k3/8/8/8/8/8/8/RK6 w - - 0 1", "a1", "a1")]
    [Arguments("KingOnB1ShortAcrossTheBoard", "4k3/8/8/8/8/8/8/1K5R w - - 0 1", "h1", "h1")]
    [Arguments("BothWings", "4k3/8/8/8/8/8/8/1R2K1R1 w - - 0 1", "b1 g1", "b1 g1")]
    [Arguments("InnerCastlingRookShort", "4k3/8/8/8/8/8/8/4K1RR w - - 0 1", "g1", "g1")]
    [Arguments("OuterCastlingRookBlockedShort", "4k3/8/8/8/8/8/8/4K1RR w - - 0 1", "h1", "")]
    [Arguments("InnerCastlingRookLong", "4k3/8/8/8/8/8/8/RR2K3 w - - 0 1", "b1", "b1")]
    [Arguments("OuterCastlingRookBlockedLong", "4k3/8/8/8/8/8/8/RR2K3 w - - 0 1", "a1", "")]
    [Arguments("RookBehindLongCastlingRook", "4k3/8/8/8/8/8/8/rR1K4 w - - 0 1", "b1", "")]
    [Arguments("QueenBehindLongCastlingRook", "4k3/8/8/8/8/8/8/qR1K4 w - - 0 1", "b1", "")]
    [Arguments("RookBehindLongCastlingRookKingStays", "4k3/8/8/8/8/8/8/rRK5 w - - 0 1", "b1", "")]
    [Arguments("BishopBehindLongCastlingRook", "4k3/8/8/8/8/8/8/bR1K4 w - - 0 1", "b1", "b1")]
    [Arguments("KnightBehindLongCastlingRook", "4k3/8/8/8/8/8/8/nR1K4 w - - 0 1", "b1", "b1")]
    [Arguments("RookBehindShortCastlingRook", "4k3/8/8/8/8/8/8/4K1Rr w - - 0 1", "g1", "")]
    [Arguments("QueenBehindShortCastlingRook", "4k3/8/8/8/8/8/8/4K1Rq w - - 0 1", "g1", "")]
    [Arguments("RookBehindShortCastlingRookThatStays", "4k3/8/8/8/8/8/8/4KR1r w - - 0 1", "f1", "")]
    [Arguments("InCheck", "4k3/8/8/8/8/8/8/R2rK2R w - - 0 1", "a1 h1", "")]
    [Arguments("AttackedTransitSquare", "r3k2r/8/8/8/8/8/6b1/RK5R w - - 0 1", "a1 h1", "a1")]
    [Arguments("AttackedKingDestination", "2r1k3/8/8/8/8/8/8/R2K4 w - - 0 1", "a1", "")]
    [Arguments("AttackedRookDestinationOnly", "k4r2/8/8/8/8/8/8/6KR w - - 0 1", "h1", "h1")]
    [Arguments("BlockedKingPath", "4k3/8/8/8/8/8/8/1K3N1R w - - 0 1", "h1", "")]
    [Arguments("BlockedRookPathOnly", "4k3/8/8/8/8/8/8/RN1K3R w - - 0 1", "a1 h1", "h1")]
    [Arguments("EnemyPieceOnKingDestination", "4k3/8/8/8/8/8/8/4K1nR w - - 0 1", "h1", "")]
    [Arguments("BlackKingStaysLong", "r1k5/8/8/8/8/8/8/4K3 b - - 0 1", "a8", "a8")]
    [Arguments("BlackRookStaysLong", "3rk3/8/8/8/8/8/8/4K3 b - - 0 1", "d8", "d8")]
    [Arguments("BlackSwapShort", "5kr1/8/8/8/8/8/8/4K3 b - - 0 1", "g8", "g8")]
    [Arguments("BlackKingLandsOnRookSquare", "4k1r1/8/8/8/8/8/8/4K3 b - - 0 1", "g8", "g8")]
    [Arguments("BlackKingOnB8LongWithRookOnA8", "rk6/8/8/8/8/8/8/4K3 b - - 0 1", "a8", "a8")]
    [Arguments("BlackBothWings", "1r2k1r1/8/8/8/8/8/8/4K3 b - - 0 1", "b8 g8", "b8 g8")]
    [Arguments("BlackRookBehindLongCastlingRook", "Rr1k4/8/8/8/8/8/8/4K3 b - - 0 1", "b8", "")]
    [Arguments("BlackQueenBehindLongCastlingRook", "Qr1k4/8/8/8/8/8/8/4K3 b - - 0 1", "b8", "")]
    [Arguments("BlackBishopBehindLongCastlingRook", "Br1k4/8/8/8/8/8/8/4K3 b - - 0 1", "b8", "b8")]
    [Arguments("BlackRookBehindShortCastlingRook", "4k1rR/8/8/8/8/8/8/4K3 b - - 0 1", "g8", "")]
    [Arguments("BlackInCheck", "r2Rk2r/8/8/8/8/8/8/4K3 b - - 0 1", "a8 h8", "")]
    [Arguments("BlackAttackedTransitSquare", "rk5r/6B1/8/8/8/8/8/4K3 b - - 0 1", "a8 h8", "a8")]
    [Arguments("BlackBlockedRookPathOnly", "rn1k3r/8/8/8/8/8/8/4K3 b - - 0 1", "a8 h8", "h8")]
    public async Task GetLegalMoves_Chess960CastlingRights_ContainExactlyTheLegalCastles(
        string _,
        string fen,
        string castlingRooks,
        string rooksThatCanCastle)
    {
        var position = Chess960.BuildPosition(fen, Chess960.Squares(castlingRooks));
        var king = (position.WhiteToMove ? position.WhiteKing : position.BlackKing).GetFirstSquare();
        var expected = Chess960.Squares(rooksThatCanCastle).Select(rook => Move.CreateCastle(king, rook));

        var castles = new Game(position).GetLegalMoves().Where(IsCastle);

        await Assert.That(castles.OrderBy(castle => castle.To)).IsEquivalentTo(expected.OrderBy(castle => castle.To));
    }

    [Test]
    public async Task HasAnyLegalMove_WhenACastleIsTheOnlyLegalMove_ReturnsTrue()
    {
        var game = new Game(Chess960.BuildPosition("k4r2/8/8/8/8/7p/7P/6KR w - - 0 1", Square.h1));

        var legalMoves = game.GetLegalMoves().ToArray();

        await Assert.That(legalMoves).IsEquivalentTo([Move.CreateCastle(Square.g1, Square.h1)]);
        await Assert.That(game.HasAnyLegalMove()).IsTrue();
        await Assert.That(game.GetOutcome()).IsNull();
    }

    private static bool IsCastle(Move move)
    {
        return move.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle;
    }
}
