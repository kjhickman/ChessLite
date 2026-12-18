using ChessLite.Parsing;

namespace ChessLite.Tests;

public class PositionTests
{
    [Test]
    public async Task EnumeratePieces_StartingPosition_Returns32Pieces()
    {
        var position = new Position();

        var pieces = position.EnumeratePieces().ToArray();

        await Assert.That(pieces.Length).IsEqualTo(32);
    }

    [Test]
    public async Task EnumeratePieces_StartingPosition_ReturnsPiecesInSquareOrder()
    {
        var position = new Position();

        var pieces = position.EnumeratePieces().ToArray();

        await Assert.That(pieces[0]).IsEqualTo((Square.a1, PieceType.WhiteRook));
        await Assert.That(pieces[1]).IsEqualTo((Square.b1, PieceType.WhiteKnight));
        await Assert.That(pieces[30]).IsEqualTo((Square.g8, PieceType.BlackKnight));
        await Assert.That(pieces[31]).IsEqualTo((Square.h8, PieceType.BlackRook));
    }

    [Test]
    public async Task EnumeratePieces_SparsePosition_DoesNotReturnEmptySquares()
    {
        var position = Fen.Parse("8/8/8/8/3q4/8/4K3/7k w - - 0 1");

        var pieces = position.EnumeratePieces().ToArray();

        await Assert.That(pieces.Length).IsEqualTo(3);
        await Assert.That(pieces[0]).IsEqualTo((Square.h1, PieceType.BlackKing));
        await Assert.That(pieces[1]).IsEqualTo((Square.e2, PieceType.WhiteKing));
        await Assert.That(pieces[2]).IsEqualTo((Square.d4, PieceType.BlackQueen));
    }

    [Test]
    public async Task PieceAt_OccupiedSquare_ReturnsPiece()
    {
        var position = new Position();

        await Assert.That(position.PieceAt(Square.e1)).IsEqualTo(PieceType.WhiteKing);
    }

    [Test]
    public async Task PieceAt_EmptySquare_ReturnsNone()
    {
        var position = new Position();

        await Assert.That(position.PieceAt(Square.e4)).IsEqualTo(PieceType.None);
    }

    [Test]
    public async Task CastlingRooks_StartingPosition_AreTheStandardRookSquares()
    {
        var position = new Position();

        await Assert.That(position.WhiteKingsideRook).IsEqualTo(Square.h1);
        await Assert.That(position.WhiteQueensideRook).IsEqualTo(Square.a1);
        await Assert.That(position.BlackKingsideRook).IsEqualTo(Square.h8);
        await Assert.That(position.BlackQueensideRook).IsEqualTo(Square.a8);
    }

    [Test]
    public async Task CastlingRooks_WhenRightIsAbsent_AreNone()
    {
        var position = Fen.Parse("r3k2r/8/8/8/8/8/8/R3K2R w Kq - 0 1");

        await Assert.That(position.WhiteKingsideRook).IsEqualTo(Square.h1);
        await Assert.That(position.WhiteQueensideRook).IsEqualTo(Square.None);
        await Assert.That(position.BlackKingsideRook).IsEqualTo(Square.None);
        await Assert.That(position.BlackQueensideRook).IsEqualTo(Square.a8);
    }

    [Test]
    public async Task CastlingRooks_Chess960Position_SurviveCloneAndToBuilder()
    {
        var position = Chess960Setup.BuildPosition("1r3kr1/8/8/8/8/8/8/R1K4R w - - 0 1", Square.a1, Square.h1, Square.b8, Square.g8);

        var clone = position.Clone();
        var builder = position.ToBuilder();
        var rebuilt = builder.BuildUnchecked();

        await Assert.That((clone.WhiteKingsideRook, clone.WhiteQueensideRook, clone.BlackKingsideRook, clone.BlackQueensideRook))
            .IsEqualTo((Square.h1, Square.a1, Square.g8, Square.b8));
        await Assert.That((builder.WhiteKingsideRook, builder.WhiteQueensideRook, builder.BlackKingsideRook, builder.BlackQueensideRook))
            .IsEqualTo((Square.h1, Square.a1, Square.g8, Square.b8));
        await Assert.That(clone.ZobristHash).IsEqualTo(position.ZobristHash);
        await Assert.That(rebuilt.ZobristHash).IsEqualTo(position.ZobristHash);
    }

    [Test]
    [Arguments("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", false)]
    [Arguments("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBKQBNR w KQkq - 0 1", true)]
    [Arguments("rkrnnqbb/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", true)]
    [Arguments("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBKQBNR w kq - 0 1", false)]
    [Arguments("4k3/8/8/8/8/8/8/R2K3R w - - 0 1", false)]
    [Arguments("4k3/8/8/8/8/8/8/4K1R1 w G - 0 1", true)]
    [Arguments("4k3/8/8/8/8/8/8/4K1RR w K - 0 1", false)]
    public async Task HasChess960CastlingRights_Fen_ReadsTheRightsItHolds(string fen, bool expected)
    {
        await Assert.That(Fen.Parse(fen).HasChess960CastlingRights).IsEqualTo(expected);
    }

    [Test]
    public async Task HasChess960CastlingRights_OffStandardRightLostByAMove_IsFalseWhileStandardRightsRemain()
    {
        var game = new Game(Fen.Parse("r3k2r/8/8/8/8/8/8/R3K1R1 w GAha - 0 1"));
        var held = game.Position.HasChess960CastlingRights;

        game.MakeUciMove("g1g2");

        using (Assert.Multiple())
        {
            await Assert.That(held).IsTrue();
            await Assert.That(game.Position.CastlingRights).IsEqualTo(CastlingRights.WhiteQueenside | CastlingRights.BlackKingside | CastlingRights.BlackQueenside);
            await Assert.That(game.Position.HasChess960CastlingRights).IsFalse();
        }
    }

    [Test]
    [Arguments("bbqnnrkr/pppppppp/8/8/8/8/PPPPPPPP/BBQNNRKR w KQkq - 0 1", "", true)]
    [Arguments("r3k2r/8/8/8/8/8/8/R3K1R1 w GAha - 0 1", "", true)]
    [Arguments("r3k2r/8/8/8/8/8/8/R3K1R1 w GAha - 0 1", "g1g2", false)]
    public async Task HasChess960CastlingRights_FenRoundTrip_KeepsTheAnswer(string fen, string uciMove, bool expected)
    {
        var game = new Game(Fen.Parse(fen));
        if (uciMove.Length > 0)
        {
            game.MakeUciMove(uciMove);
        }

        var reparsed = Fen.Parse(Fen.Format(game.Position));

        using (Assert.Multiple())
        {
            await Assert.That(reparsed).IsEqualTo(game.Position);
            await Assert.That(game.Position.HasChess960CastlingRights).IsEqualTo(expected);
            await Assert.That(reparsed.HasChess960CastlingRights).IsEqualTo(expected);
            await Assert.That(game.Position.ToBuilder().Build().HasChess960CastlingRights).IsEqualTo(expected);
        }
    }

    [Test]
    public async Task PieceAt_InvalidSquare_Throws()
    {
        var position = new Position();

        await Assert.That(() => position.PieceAt(Square.None)).Throws<ArgumentOutOfRangeException>();
    }
}
