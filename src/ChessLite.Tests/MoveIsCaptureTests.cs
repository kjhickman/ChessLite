using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class MoveIsCaptureTests
{
    [Test]
    [Arguments(PieceType.None, false)]
    [Arguments(PieceType.WhitePawn, true)]
    [Arguments(PieceType.BlackKnight, true)]
    [Arguments(PieceType.BlackKing, true)]
    public async Task IsCapture_ConstructedMove_FollowsTheCapturedPiece(PieceType captured, bool expected)
    {
        var move = new Move(Square.d4, Square.e5, PromotedPieceType.None, PieceType.WhiteBishop, captured, SpecialMoveType.None);

        await Assert.That(move.IsCapture).IsEqualTo(expected);
        await Assert.That(move.CapturedPieceType).IsEqualTo(captured);
    }

    [Test]
    public async Task IsCapture_FactoryMoves_HoldsOnlyForMovesThatCapture()
    {
        Move[] capturing =
        [
            Move.CreateCapture(Square.d4, Square.e5, PieceType.WhiteBishop, PieceType.BlackKnight),
            Move.CreatePromotion(Square.g7, Square.h8, PieceType.WhitePawn, PieceType.BlackRook, PromotedPieceType.Queen),
            Move.CreateEnPassant(Square.e5, Square.d6, PlayerColor.White),
            Move.CreateEnPassant(Square.e4, Square.d3, PlayerColor.Black),
        ];
        Move[] quiet =
        [
            Move.CreateQuiet(Square.g1, Square.f3, PieceType.WhiteKnight),
            Move.CreatePromotion(Square.g7, Square.g8, PieceType.WhitePawn, PromotedPieceType.Queen),
            Move.CreateDoublePawnPush(Square.e2, Square.e4, PieceType.WhitePawn),
            Move.CreateShortCastle(PlayerColor.White),
            Move.CreateLongCastle(PlayerColor.Black),
            Move.NullMove,
        ];

        await Assert.That(capturing.All(move => move.IsCapture && move.CapturedPieceType != PieceType.None)).IsTrue();
        await Assert.That(quiet.Any(move => move.IsCapture || move.CapturedPieceType != PieceType.None)).IsFalse();
    }

    [Test]
    [Arguments("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 8)]
    [Arguments("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1", 1)]
    [Arguments("k6r/6P1/8/8/8/8/8/4K3 w - - 0 1", 4)]
    public async Task IsCapture_LegalMoves_HoldsExactlyForMovesOntoOrPastAnEnemyPiece(string fen, int expectedCaptures)
    {
        var position = Fen.Parse(fen);
        var moves = position.GetLegalMoves();

        var captures = moves.Where(move => move.IsCapture).ToArray();

        await Assert.That(captures.Length).IsEqualTo(expectedCaptures);
        await Assert.That(captures.All(move => position.PieceAt(move.CaptureSquare) == move.CapturedPieceType)).IsTrue();
        await Assert.That(moves.Except(captures).All(move => move.CapturedPieceType == PieceType.None)).IsTrue();
    }
}
