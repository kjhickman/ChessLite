using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class GameMoveTests
{
    [Test]
    public async Task MakeSanMove_SimpleMove_UpdatesPosition()
    {
        var game = new Game();

        game.MakeSanMove("e4");

        await Assert.That(game.Position.WhitePawns.Intersects(Square.e2)).IsFalse();
        await Assert.That(game.Position.WhitePawns.Intersects(Square.e4)).IsTrue();
        await Assert.That(game.Position.EnPassantTarget).IsEqualTo(Square.e3);
        await Assert.That(game.Position.SideToMove).IsEqualTo(PlayerColor.Black);
    }

    [Test]
    public async Task MakeSanMove_CheckSuffix_UpdatesPositionAndCheck()
    {
        var game = new Game();

        game.MakeUciMove("e2e4");
        game.MakeUciMove("f7f6");

        game.MakeSanMove("Qh5+");

        await Assert.That(game.Position.WhiteQueens.Intersects(Square.h5)).IsTrue();
        await Assert.That(game.Position.IsInCheck()).IsTrue();
        await Assert.That(game.Position.SideToMove).IsEqualTo(PlayerColor.Black);
    }

    [Test]
    public async Task MakeSanMove_IllegalMove_ThrowsArgumentException()
    {
        var game = new Game();

        var exception = Assert.Throws<ArgumentException>(() => game.MakeSanMove("e5"));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task MakeSanMove_AmbiguousMove_ThrowsArgumentException()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/8/8/3N3N/4K3 w - - 0 1"));

        var exception = Assert.Throws<ArgumentException>(() => game.MakeSanMove("Nf3"));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task MakeSanMove_KingMoveToItsCastleSquareTwoFilesAway_PlaysTheCastle()
    {
        var game = new Game(Fen.Parse("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1"));

        game.MakeSanMove("Kg1");

        await Assert.That(game.GetMoveHistory()).IsEquivalentTo([Move.CreateShortCastle(PlayerColor.White)]);
    }

    [Test]
    public async Task MakeUciMove_LegalMove_UpdatesPosition()
    {
        var game = new Game();

        game.MakeUciMove("e2e4");

        await Assert.That(game.Position.WhitePawns.Intersects(Square.e2)).IsFalse();
        await Assert.That(game.Position.WhitePawns.Intersects(Square.e4)).IsTrue();
        await Assert.That(game.Position.EnPassantTarget).IsEqualTo(Square.e3);
        await Assert.That(game.Position.SideToMove).IsEqualTo(PlayerColor.Black);
    }

    [Test]
    public async Task MakeUciMove_IllegalMove_ThrowsArgumentException()
    {
        var game = new Game();

        var exception = Assert.Throws<ArgumentException>(() => game.MakeUciMove("e2e5"));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task MakeUciMove_InvalidPromotionSuffix_ThrowsArgumentException()
    {
        var game = new Game();

        var exception = Assert.Throws<ArgumentException>(() => game.MakeUciMove("g1f3x"));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    [Arguments("e2")]
    [Arguments("e2e9")]
    [Arguments("E2E4")]
    [Arguments("garbage")]
    public async Task MakeUciMove_MalformedText_ThrowsArgumentException(string uci)
    {
        var game = new Game();

        var exception = Assert.Throws<ArgumentException>(() => game.MakeUciMove(uci));

        await Assert.That(exception.ParamName).IsEqualTo("uciMove");
    }

    [Test]
    public async Task WriteLegalMovesFrom_InitialPawn_ReturnsPawnMoves()
    {
        var game = new Game();
        Span<Move> moves = stackalloc Move[4];

        var count = game.Position.WriteLegalMovesFrom(Square.e2, moves);
        var writtenMoves = moves[..count].ToArray();

        await Assert.That(count).IsEqualTo(2);
        await Assert.That(writtenMoves).Contains(x => x.To == Square.e3);
        await Assert.That(writtenMoves).Contains(x => x.To == Square.e4);
    }

    [Test]
    public async Task TryGetLegalMove_LegalMove_ReturnsMove()
    {
        var game = new Game();

        var found = game.Position.TryGetLegalMove(Square.e2, Square.e4, PromotedPieceType.None, out var move);

        await Assert.That(found).IsTrue();
        await Assert.That(move.From).IsEqualTo(Square.e2);
        await Assert.That(move.To).IsEqualTo(Square.e4);
    }

    [Test]
    public async Task TryGetLegalMove_IllegalMove_ReturnsFalse()
    {
        var game = new Game();

        var found = game.Position.TryGetLegalMove(Square.e2, Square.e5, PromotedPieceType.None, out var move);

        await Assert.That(found).IsFalse();
        await Assert.That(move).IsEqualTo(Move.NullMove);
    }

    [Test]
    public async Task TryGetLegalMove_Promotion_MatchesPromotionPiece()
    {
        var game = new Game(Fen.Parse("k7/4P3/8/8/8/8/8/4K3 w - - 0 1"));

        var foundQueen = game.Position.TryGetLegalMove(Square.e7, Square.e8, PromotedPieceType.Queen, out var queenMove);
        var foundNoPromotion = game.Position.TryGetLegalMove(Square.e7, Square.e8, PromotedPieceType.None, out _);

        await Assert.That(foundQueen).IsTrue();
        await Assert.That(queenMove.PromotedPieceType).IsEqualTo(PromotedPieceType.Queen);
        await Assert.That(foundNoPromotion).IsFalse();
    }

    [Test]
    public async Task TryMakeMove_WhenMoveIsLegal_MakesCanonicalMove()
    {
        var game = new Game();
        var nonCanonicalMove = Move.CreateQuiet(Square.e2, Square.e4, PieceType.WhitePawn);

        var moved = game.TryMakeMove(nonCanonicalMove);

        await Assert.That(moved).IsTrue();
        await Assert.That(game.Position.WhitePawns.Intersects(Square.e4)).IsTrue();
        await Assert.That(game.Position.EnPassantTarget).IsEqualTo(Square.e3);
    }

    [Test]
    public async Task TryMakeMove_WhenMoveIsIllegal_LeavesGameUnchanged()
    {
        var game = new Game();
        var fenBefore = Fen.Format(game);
        var hashBefore = game.Position.ZobristHash;
        var illegalMove = Move.CreateQuiet(Square.e2, Square.e5, PieceType.WhitePawn);

        var moved = game.TryMakeMove(illegalMove);

        await Assert.That(moved).IsFalse();
        await Assert.That(Fen.Format(game)).IsEqualTo(fenBefore);
        await Assert.That(game.Position.ZobristHash).IsEqualTo(hashBefore);
        await Assert.That(game.GetMoveHistory()).IsEmpty();
    }

    [Test]
    public async Task MakeMove_WhenMoveIsIllegal_ThrowsAndLeavesGameUnchanged()
    {
        var game = new Game();
        var fenBefore = Fen.Format(game);
        var illegalMove = Move.CreateQuiet(Square.e2, Square.e5, PieceType.WhitePawn);

        var exception = Assert.Throws<ArgumentException>(() => game.MakeMove(illegalMove));

        await Assert.That(exception).IsNotNull();
        await Assert.That(Fen.Format(game)).IsEqualTo(fenBefore);
        await Assert.That(game.GetMoveHistory()).IsEmpty();
    }

    [Test]
    public async Task WriteLegalMoves_WhenKingsAreAdjacent_DoesNotGenerateKingCapture()
    {
        var game = new Game(Fen.Parse("8/8/8/8/8/8/4k3/4K3 w - - 0 1"));
        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];

        var moveCount = game.Position.WriteLegalMoves(moves);

        await Assert.That(moves[..moveCount].ToArray()).DoesNotContain(x => x.From == Square.e1 && x.To == Square.e2);
    }

    [Test]
    public async Task TryMakeMove_WhenNonMovingKingCanBeCaptured_RejectsMoveWithoutMutation()
    {
        var game = new Game(Fen.Parse("4k3/4R3/8/8/8/8/8/4K3 w - - 0 1"));
        var fenBefore = Fen.Format(game);
        var kingCapture = Move.CreateCapture(Square.e7, Square.e8, PieceType.WhiteRook, PieceType.BlackKing);

        var moved = game.TryMakeMove(kingCapture);

        await Assert.That(moved).IsFalse();
        await Assert.That(Fen.Format(game)).IsEqualTo(fenBefore);
        await Assert.That(game.GetMoveHistory()).IsEmpty();
    }

    [Test]
    public async Task MakeNullMove_WhenCurrentSideIsInCheck_ThrowsWithoutMutation()
    {
        var game = new Game(Fen.Parse("k3r3/8/8/8/8/8/8/4K3 w - - 0 1"));
        var fenBefore = Fen.Format(game);

        var exception = Assert.Throws<InvalidOperationException>(() => game.MakeNullMove());

        await Assert.That(exception).IsNotNull();
        await Assert.That(Fen.Format(game)).IsEqualTo(fenBefore);
        await Assert.That(game.GetMoveHistory()).IsEmpty();
    }
}
