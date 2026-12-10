using ChessLite.Parsing;
using ChessLite.Movement;
using ChessLite.State;

namespace ChessLite.Tests;

public class UnmakeMoveTests
{
    [Test]
    public async Task UnmakeMove_NullMove_RestoresOriginalPosition()
    {
        const string fen = "rnbqkbnr/pppp1ppp/8/4p3/3PP3/8/PPP2PPP/RNBQKBNR b KQkq d3 0 2";
        var expected = Fen.Parse(fen);
        var game = new Game(expected);
        var position = game.Position;

        game.MakeNullMove();
        game.UndoMove();

        await Assert.That(position).IsEquivalentTo(expected);
    }

    [Test]
    public async Task UnmakeMove_WhenNullMoveIsNestedAfterNormalMove_RestoresOriginalPosition()
    {
        var game = new Game();
        var expected = Fen.Format(game);

        game.MakeUciMove("e2e4");
        game.MakeNullMove();
        game.UndoMove();
        game.UndoMove();

        await Assert.That(Fen.Format(game)).IsEqualTo(expected);
    }

    [Test]
    public async Task LegalMoves_WhenBlackKingOnE7AndWhiteBishopAttacksD7_ExcludesE7D7()
    {
        const string fen = "r1bn1b1r/ppq1kppp/4pn2/1B6/3P4/1QN2N2/PP3PPP/R1B2RK1 b - - 8 11";
        var game = new Game(Fen.Parse(fen));

        Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var moveCount = game.WriteLegalMoves(moves);
        var containsIllegalKingMove = false;

        for (var i = 0; i < moveCount; i++)
        {
            containsIllegalKingMove |= moves[i].ToString() == "e7d7";
        }

        await Assert.That(containsIllegalKingMove).IsFalse();
    }

    [Test]
    public async Task LegalMoves_WhenBlockerMovesOffEnemyBishopRay_RefreshesEnemyAttacks()
    {
        const string fen = "r1b2b1r/ppq1kppp/2n1pn2/1B6/3P4/1QN2N2/PP3PPP/R1B2RK1 b - - 8 11";
        var game = new Game(Fen.Parse(fen));

        game.MakeUciMove("c6d8");
        game.MakeNullMove();

        Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var moveCount = game.WriteLegalMoves(moves);
        var containsIllegalKingMove = false;

        for (var i = 0; i < moveCount; i++)
        {
            containsIllegalKingMove |= moves[i].ToString() == "e7d7";
        }

        await Assert.That(containsIllegalKingMove).IsFalse();
    }

    [Test]
    public async Task UnmakeMove_KingsideCastlingWhite_RestoresOriginalPosition()
    {
        const string fen = "3k4/8/8/8/8/8/8/4K2R w K - 0 1";
        var expected = Fen.Parse(fen);
        var game = new Game(expected);
        var position = game.Position;

        game.MakeUciMove("e1g1");
        game.UndoMove();

        await Assert.That(position).IsEquivalentTo(expected);
    }

    [Test]
    public async Task UnmakeMove_QueensideCastlingWhite_RestoresOriginalPosition()
    {
        const string fen = "3k4/8/8/8/8/8/8/R3K3 w Q - 0 1";
        var expected = Fen.Parse(fen);
        var game = new Game(expected);
        var position = game.Position;

        game.MakeUciMove("e1c1");
        game.UndoMove();

        await Assert.That(position).IsEquivalentTo(expected);
    }

    [Test]
    public async Task UnmakeMove_KingsideCastlingBlack_RestoresOriginalPosition()
    {
        const string fen = "4k2r/8/8/8/8/8/8/4K3 b k - 0 1";
        var expected = Fen.Parse(fen);
        var game = new Game(expected);
        var position = game.Position;

        game.MakeUciMove("e8g8");
        game.UndoMove();

        await Assert.That(position).IsEquivalentTo(expected);
    }

    [Test]
    public async Task UnmakeMove_QueensideCastlingBlack_RestoresOriginalPosition()
    {
        const string fen = "r3k3/8/8/8/8/8/8/4K3 b q - 0 1";
        var expected = Fen.Parse(fen);
        var game = new Game(expected);
        var position = game.Position;

        game.MakeUciMove("e8c8");
        game.UndoMove();

        await Assert.That(position).IsEquivalentTo(expected);
    }

    [Test]
    public async Task UnmakeMove_DoublePawnPushWhite_RestoresOriginalPosition()
    {
        var expected = new Position();
        var game = new Game(expected);
        var position = game.Position;

        game.MakeUciMove("e2e4");
        game.UndoMove();

        await Assert.That(position).IsEquivalentTo(expected);
    }

    [Test]
    public async Task UnmakeMove_DoublePawnPushBlack_RestoresOriginalPosition()
    {
        var game = new Game();
        var position = game.Position;
        game.MakeUciMove("a2a3");

        var expected = new Position();
        var expectedGame = new Game(expected);

        expectedGame.MakeUciMove("a2a3");
        expected = expectedGame.Position;

        game.MakeUciMove("e7e5");
        game.UndoMove();

        await Assert.That(position).IsEquivalentTo(expected);
    }

    [Test]
    [Arguments("q")]
    [Arguments("r")]
    [Arguments("b")]
    [Arguments("n")]
    public async Task UnmakeMove_PromotionWhite_RestoresOriginalPosition(string promo)
    {
        const string fen = "3k4/6P1/8/8/8/8/8/3K4 w - - 0 1";
        var expected = Fen.Parse(fen);
        var game = new Game(expected);
        var position = game.Position;

        var move = $"g7g8{promo}";
        game.MakeUciMove(move);
        game.UndoMove();

        await Assert.That(position).IsEquivalentTo(expected);
    }

    [Test]
    [Arguments("q")]
    [Arguments("r")]
    [Arguments("b")]
    [Arguments("n")]
    public async Task UnmakeMove_PromotionBlack_RestoresOriginalPosition(string promo)
    {
        const string fen = "3k4/8/8/8/8/8/p7/3K4 b - - 0 1";
        var expected = Fen.Parse(fen);
        var game = new Game(expected);
        var position = game.Position;

        var move = $"a2a1{promo}";
        game.MakeUciMove(move);
        game.UndoMove();

        await Assert.That(position).IsEquivalentTo(expected);
    }

    [Test]
    public async Task UnmakeMove_EnPassantWhite_RestoresOriginalPosition()
    {
        const string fen = "4k3/8/8/3Pp3/8/8/8/4K3 w - e6 0 1";
        var expected = Fen.Parse(fen);
        var game = new Game(expected);
        var position = game.Position;

        game.MakeUciMove("d5e6");
        game.UndoMove();

        await Assert.That(position).IsEquivalentTo(expected);
    }

    [Test]
    public async Task UnmakeMove_EnPassantBlack_RestoresOriginalPosition()
    {
        const string fen = "4k3/8/8/8/3pP3/8/8/4K3 b - e3 0 1";
        var expected = Fen.Parse(fen);
        var game = new Game(expected);
        var position = game.Position;

        game.MakeUciMove("d4e3");
        game.UndoMove();

        await Assert.That(position).IsEquivalentTo(expected);
    }

    [Test]
    public async Task UnmakeMove_WhenKnightCaptures_RestoresOriginalPosition()
    {
        const string fen = "rnbqkbnr/ppp2ppp/8/3pp3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 0 3";
        var expected = Fen.Parse(fen);
        var game = new Game(expected);
        var position = game.Position;

        game.MakeUciMove("f3e5");
        var intermediatePosition = Fen.Parse("rnbqkbnr/ppp2ppp/8/3pN3/4P3/8/PPPP1PPP/RNBQKB1R b KQkq - 0 3");
        await Assert.That(position).IsEquivalentTo(intermediatePosition);

        game.UndoMove();

        await Assert.That(position).IsEquivalentTo(expected);
    }
}
