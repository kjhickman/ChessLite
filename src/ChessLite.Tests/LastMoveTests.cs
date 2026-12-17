using ChessLite.Parsing;

namespace ChessLite.Tests;

public class LastMoveTests
{
    private const string CastlingFen = "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1";

    [Test]
    public async Task LastMove_NewGame_IsNullMove()
    {
        await Assert.That(new Game().LastMove).IsEqualTo(Move.NullMove);
    }

    [Test]
    public async Task LastMove_AfterMakeMoveWithHandBuiltMove_IsTheMatchedLegalMove()
    {
        var game = new Game();
        var handBuilt = Move.CreateQuiet(Square.e2, Square.e4, PieceType.WhitePawn);

        game.MakeMove(handBuilt);

        await Assert.That(game.LastMove).IsNotEqualTo(handBuilt);
        await Assert.That(game.LastMove).IsEqualTo(Move.CreateDoublePawnPush(Square.e2, Square.e4, PieceType.WhitePawn));
    }

    [Test]
    public async Task LastMove_AfterUciAndSanMoves_IsTheMovePlayed()
    {
        var game = new Game(Fen.Parse(CastlingFen));

        game.MakeUciMove("e1g1");
        var afterUci = game.LastMove;
        game.MakeSanMove("O-O-O");
        var afterSan = game.LastMove;

        await Assert.That(afterUci).IsEqualTo(Move.CreateShortCastle(PlayerColor.White));
        await Assert.That(afterSan).IsEqualTo(Move.CreateLongCastle(PlayerColor.Black));
    }

    [Test]
    public async Task LastMove_AfterRejectedMove_IsUnchanged()
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        var before = game.LastMove;

        var made = game.TryMakeMove(Move.CreateQuiet(Square.e7, Square.e4, PieceType.BlackPawn));

        await Assert.That(made).IsFalse();
        await Assert.That(game.LastMove).IsEqualTo(before);
    }

    [Test]
    public async Task LastMove_AfterNullMove_IsNullMoveUntilItIsUndone()
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        var push = game.LastMove;

        game.MakeNullMove();
        var afterNull = game.LastMove;
        game.UndoMove();

        await Assert.That(afterNull).IsEqualTo(Move.NullMove);
        await Assert.That(game.LastMove).IsEqualTo(push);
    }

    [Test]
    public async Task LastMove_AfterUndoingEveryMove_IsNullMove()
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        game.MakeUciMove("e7e5");

        game.UndoMove();
        var afterFirstUndo = game.LastMove;
        game.UndoMove();

        await Assert.That(afterFirstUndo.ToString()).IsEqualTo("e2e4");
        await Assert.That(game.LastMove).IsEqualTo(Move.NullMove);
    }

    [Test]
    public async Task LastMove_CloneAndReset_FollowTheHistory()
    {
        var game = new Game();
        game.MakeUciMove("g1f3");

        var clone = game.Clone();
        game.ResetPosition(Fen.Parse(CastlingFen));

        await Assert.That(clone.LastMove.ToString()).IsEqualTo("g1f3");
        await Assert.That(game.LastMove).IsEqualTo(Move.NullMove);
    }

    [Test]
    public async Task MoveCount_NullMoveAndEmptyHistory_TellsApartWhatLastMoveCannot()
    {
        var game = new Game();
        var newGameCount = game.MoveCount;

        game.MakeNullMove();

        await Assert.That(game.LastMove).IsEqualTo(Move.NullMove);
        await Assert.That(newGameCount).IsEqualTo(0);
        await Assert.That(game.MoveCount).IsEqualTo(1);
    }

    [Test]
    public async Task MoveCount_MovesUndoAndReset_CountsTheMovesUndoMoveCanUndo()
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        game.MakeSanMove("e5");
        game.MakeNullMove();
        var afterMoves = game.MoveCount;

        game.UndoMove();
        var afterUndo = game.MoveCount;
        var clone = game.Clone();
        game.ResetPosition(Fen.Parse(CastlingFen));

        await Assert.That(afterMoves).IsEqualTo(3);
        await Assert.That(afterUndo).IsEqualTo(2);
        await Assert.That(clone.MoveCount).IsEqualTo(2);
        await Assert.That(game.MoveCount).IsEqualTo(0);
    }

    [Test]
    public async Task From_LastMoveOfChess960Castle_ReportsTheRealRookSquares()
    {
        var game = new Game(Fen.Parse("rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1"));

        game.MakeUciMove("b1a1", chess960: true);
        var delta = MoveDelta.From(game.LastMove);

        await Assert.That(delta.Removed.ToString()).IsEqualTo("[b1: WhiteKing, a1: WhiteRook]");
        await Assert.That(delta.Added.ToString()).IsEqualTo("[c1: WhiteKing, d1: WhiteRook]");
    }

    [Test]
    public async Task From_NullMove_IsEmpty()
    {
        await Assert.That(MoveDelta.From(Move.NullMove)).IsEqualTo(MoveDelta.Empty);
    }

    [Test]
    public async Task Reverse_CaptureDelta_SwapsRemovedAndAdded()
    {
        var game = new Game(Fen.Parse("4k3/8/8/4n3/3B4/8/8/4K3 w - - 0 1"));
        game.MakeUciMove("d4e5");
        var delta = MoveDelta.From(game.LastMove);

        var reversed = delta.Reverse();

        await Assert.That(reversed.Removed).IsEqualTo(delta.Added);
        await Assert.That(reversed.Added).IsEqualTo(delta.Removed);
        await Assert.That(reversed.Reverse()).IsEqualTo(delta);
        await Assert.That(MoveDelta.Empty.Reverse()).IsEqualTo(MoveDelta.Empty);
    }
}
