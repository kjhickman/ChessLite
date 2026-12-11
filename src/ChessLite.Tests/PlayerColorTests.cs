using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class PlayerColorTests
{
    [Test]
    [Arguments(PlayerColor.White, PlayerColor.Black)]
    [Arguments(PlayerColor.Black, PlayerColor.White)]
    public async Task Opponent_EitherColor_ReturnsTheOtherColor(PlayerColor color, PlayerColor expected)
    {
        await Assert.That(color.Opponent()).IsEqualTo(expected);
    }

    [Test]
    [Arguments("4k3/8/8/8/8/8/8/4K3 w - - 0 1", PlayerColor.White)]
    [Arguments("4k3/8/8/8/8/8/8/4K3 b - - 0 1", PlayerColor.Black)]
    public async Task SideToMove_ParsedPosition_MatchesTheFenField(string fen, PlayerColor expected)
    {
        await Assert.That(Fen.Parse(fen).SideToMove).IsEqualTo(expected);
    }

    [Test]
    public async Task SideToMove_AfterEachMove_PassesToTheOpponent()
    {
        var game = new Game();

        game.MakeUciMove("e2e4");
        var afterWhite = game.Position.SideToMove;
        game.MakeUciMove("e7e5");
        var afterBlack = game.Position.SideToMove;

        await Assert.That(afterWhite).IsEqualTo(PlayerColor.Black);
        await Assert.That(afterBlack).IsEqualTo(PlayerColor.White);
    }

    [Test]
    public async Task PositionSetup_SideToMove_DefaultsToWhiteAndBuildsTheChosenSide()
    {
        var setup = PositionSetup.CreateInitial();
        var defaultSide = setup.SideToMove;

        setup.SideToMove = PlayerColor.Black;
        var position = setup.Build();

        await Assert.That(defaultSide).IsEqualTo(PlayerColor.White);
        await Assert.That(position.SideToMove).IsEqualTo(PlayerColor.Black);
        await Assert.That(position.ToSetup().SideToMove).IsEqualTo(PlayerColor.Black);
        await Assert.That(Fen.Format(position)).IsEqualTo("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR b KQkq - 0 1");
    }

    [Test]
    public async Task PositionSetup_SideToMoveOutsideTheEnum_ThrowsAndKeepsTheSide()
    {
        var setup = PositionSetup.CreateInitial();
        setup.SideToMove = PlayerColor.Black;

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => setup.SideToMove = (PlayerColor)2);

        await Assert.That(exception).IsNotNull();
        await Assert.That(setup.SideToMove).IsEqualTo(PlayerColor.Black);
    }

    [Test]
    [Arguments(PlayerColor.White, Square.e1, Square.g1, Square.c1, PieceType.WhiteKing)]
    [Arguments(PlayerColor.Black, Square.e8, Square.g8, Square.c8, PieceType.BlackKing)]
    public async Task CreateCastle_ByColor_MovesThatColorsKing(PlayerColor color, Square from, Square shortTo, Square longTo, PieceType king)
    {
        var shortCastle = Move.CreateShortCastle(color);
        var longCastle = Move.CreateLongCastle(color);

        await Assert.That((shortCastle.From, shortCastle.To, shortCastle.PieceType)).IsEqualTo((from, shortTo, king));
        await Assert.That((longCastle.From, longCastle.To, longCastle.PieceType)).IsEqualTo((from, longTo, king));
    }

    [Test]
    [Arguments(PlayerColor.White, Square.e5, Square.d6, PieceType.WhitePawn, PieceType.BlackPawn, Square.d5)]
    [Arguments(PlayerColor.Black, Square.e4, Square.d3, PieceType.BlackPawn, PieceType.WhitePawn, Square.d4)]
    public async Task CreateEnPassant_ByColor_CapturesTheOtherColorsPawn(
        PlayerColor color, Square from, Square to, PieceType pawn, PieceType captured, Square captureSquare)
    {
        var move = Move.CreateEnPassant(from, to, color);

        await Assert.That((move.PieceType, move.CapturedPieceType, move.CaptureSquare)).IsEqualTo((pawn, captured, captureSquare));
        await Assert.That(move.SpecialMoveType).IsEqualTo(SpecialMoveType.EnPassant);
    }

    [Test]
    [Arguments(PlayerColor.White, Square.e2, Square.d3, Square.f3)]
    [Arguments(PlayerColor.Black, Square.e7, Square.d6, Square.f6)]
    public async Task Attacks_ByColor_AnswerForThatSide(PlayerColor color, Square pawn, Square left, Square right)
    {
        var position = new Position();
        var expected = Bitboard.Mask(left) | Bitboard.Mask(right);

        await Assert.That(Attacks.GetPawnAttacks(pawn, color)).IsEqualTo(expected);
        await Assert.That(Attacks.GetPawnAttacks(Bitboard.Mask(pawn), color)).IsEqualTo(expected);
        await Assert.That(position.IsSquareAttacked(left, color)).IsTrue();
        await Assert.That(position.IsSquareAttacked(left, color.Opponent())).IsFalse();
        await Assert.That(position.GetAttacks(color).Intersects(left)).IsTrue();
        await Assert.That(position.GetAttacks(color.Opponent()).Intersects(left)).IsFalse();
    }
}
