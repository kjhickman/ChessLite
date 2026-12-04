using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;
using ChessLite.Movement;

namespace ChessLite.Tests;

public class MakeMoveTests
{
    [Test]
    [Arguments("StartingPosition", "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1")]
    [Arguments("ComplexMiddlegame", "r1bqkb1r/pppp1ppp/2n2n2/1B2p3/4P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4")]
    [Arguments("OpenPosition", "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1")]
    [Arguments("PromotionPosition", "8/P6k/8/8/8/8/6Kp/8 w - - 0 1")]
    [Arguments("EnPassantPosition", "8/8/8/8/3pP3/8/8/4K2k b - e3 0 1")]
    public async Task MakeMove_AllLegalMoves_IncrementalZobristMatchesFullRecompute(string _, string fen)
    {
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;
        var originalHash = position.ZobristHash;

        var moves = new Move[218];
        var moveCount = game.WriteLegalMoves(moves);

        for (var i = 0; i < moveCount; i++)
        {
            game.MakeMoveUnchecked(moves[i]);

            await Assert.That(position.ZobristHash).IsEqualTo(Zobrist.ComputeHash(position));
            await AssertPositionInternalsAreConsistent(position);

            game.UndoMove();

            await Assert.That(position.ZobristHash).IsEqualTo(originalHash);
            await Assert.That(position.ZobristHash).IsEqualTo(Zobrist.ComputeHash(position));
            await AssertPositionInternalsAreConsistent(position);
        }
    }

    [Test]
    public async Task MakeNullMove_IncrementalZobristMatchesFullRecompute()
    {
        const string fen = "rnbqkbnr/pppp1ppp/8/4p3/3PP3/8/PPP2PPP/RNBQKBNR b KQkq d3 0 2";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;
        var originalHash = position.ZobristHash;

        game.MakeNullMove();

        await Assert.That(position.ZobristHash).IsEqualTo(Zobrist.ComputeHash(position));
        await AssertPositionInternalsAreConsistent(position);

        game.UndoMove();

        await Assert.That(position.ZobristHash).IsEqualTo(originalHash);
        await Assert.That(position.ZobristHash).IsEqualTo(Zobrist.ComputeHash(position));
        await AssertPositionInternalsAreConsistent(position);
    }

    [Test]
    public async Task MakeMove_NullMove_UpdatesStateWithoutMovingPieces()
    {
        const string fen = "rnbqkbnr/pppp1ppp/8/4p3/3PP3/8/PPP2PPP/RNBQKBNR b KQkq d3 0 2";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;
        var expected = Fen.Parse(fen);
        var originalHash = position.ZobristHash;

        game.MakeNullMove();

        await Assert.That(position.WhiteToMove).IsTrue();
        await Assert.That(position.EnPassantTarget).IsEqualTo(Square.None);
        await Assert.That(position.HalfmoveClock).IsEqualTo(0);
        await Assert.That(position.FullmoveNumber).IsEqualTo(2);
        await Assert.That(position.ZobristHash).IsNotEqualTo(originalHash);
        await Assert.That(position.WhitePieces).IsEqualTo(expected.WhitePieces);
        await Assert.That(position.BlackPieces).IsEqualTo(expected.BlackPieces);
        await Assert.That(position.AllPieces).IsEqualTo(expected.AllPieces);
        await Assert.That(position.Mailbox).IsEquivalentTo(expected.Mailbox);
    }

    [Test]
    public async Task Move_NullMove_EqualsDefaultMove()
    {
        await Assert.That(Move.NullMove).IsEqualTo(default(Move));
    }

    [Test]
    public async Task Move_ToString_KnightPromotion_UsesUciKnightLetter()
    {
        var move = Move.CreatePromotion(Square.e7, Square.e8, PieceType.WhitePawn, PromotedPieceType.Knight);

        await Assert.That(move.ToString()).IsEqualTo("e7e8n");
    }

    [Test]
    public async Task MakeMove_CastlingKingsideWhite_UpdatesKingAndRookPositions()
    {
        const string fen = "3k4/8/8/8/8/8/8/4K2R w K - 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;

        game.MakeUciMove("e1g1");

        await Assert.That(position.WhiteKing.GetFirstSquare()).IsEqualTo(Square.g1);
        await Assert.That(position.WhiteRooks).IsEqualTo(Bitboard.Mask(Square.f1));
        await Assert.That(position.CastlingRights).IsEqualTo(CastlingRights.None);
    }

    [Test]
    public async Task MakeMove_CastlingQueensideWhite_UpdatesKingAndRookPositions()
    {
        const string fen = "3k4/8/8/8/8/8/8/R3K3 w Q - 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;

        game.MakeUciMove("e1c1");

        await Assert.That(position.WhiteKing.GetFirstSquare()).IsEqualTo(Square.c1);
        await Assert.That(position.WhiteRooks).IsEqualTo(Bitboard.Mask(Square.d1));
        await Assert.That(position.CastlingRights).IsEqualTo(CastlingRights.None);
    }

    [Test]
    public async Task MakeMove_CastlingKingsideBlack_UpdatesKingAndRookPositions()
    {
        const string fen = "4k2r/8/8/8/8/8/8/4K3 b k - 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;

        game.MakeUciMove("e8g8");

        await Assert.That(position.BlackKing.GetFirstSquare()).IsEqualTo(Square.g8);
        await Assert.That(position.BlackRooks).IsEqualTo(Bitboard.Mask(Square.f8));
        await Assert.That(position.CastlingRights).IsEqualTo(CastlingRights.None);
    }

    [Test]
    public async Task MakeMove_CastlingQueensideBlack_UpdatesKingAndRookPositions()
    {
        const string fen = "r3k3/8/8/8/8/8/8/4K3 b q - 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;

        game.MakeUciMove("e8c8");

        await Assert.That(position.BlackKing).IsEqualTo(Bitboard.Mask(Square.c8));
        await Assert.That(position.BlackRooks).IsEqualTo(Bitboard.Mask(Square.d8));
        await Assert.That(position.CastlingRights).IsEqualTo(CastlingRights.None);
    }

    [Test]
    public async Task MakeMove_DoublePawnPushWhite_SetsEnPassantTarget()
    {
        var game = new Game();
        var position = game.Position;
        game.MakeUciMove("e2e4");

        await Assert.That(position.WhitePawns.Intersects(Square.e2)).IsFalse();
        await Assert.That(position.WhitePawns.Intersects(Square.e4)).IsTrue();
        await Assert.That(position.EnPassantTarget).IsEqualTo(Square.e3);
    }

    [Test]
    public async Task MakeMove_DoublePawnPushBlack_SetsEnPassantTarget()
    {
        var game = new Game();
        var position = game.Position;
        game.MakeUciMove("a2a3");
        game.MakeUciMove("e7e5");

        await Assert.That(position.BlackPawns.Intersects(Square.e7)).IsFalse();
        await Assert.That(position.BlackPawns.Intersects(Square.e5)).IsTrue();
        await Assert.That(position.EnPassantTarget).IsEqualTo(Square.e6);
    }

    [Test]
    [Arguments("q", PromotedPieceType.Queen)]
    [Arguments("r", PromotedPieceType.Rook)]
    [Arguments("b", PromotedPieceType.Bishop)]
    [Arguments("n", PromotedPieceType.Knight)]
    public async Task MakeMove_PromotionWhite_UpdatesPiece(string promo, PromotedPieceType expectedType)
    {
        const string fen = "3k4/6P1/8/8/8/8/8/3K4 w - - 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;
        var move = $"g7g8{promo}";
        game.MakeUciMove(move);

        await Assert.That(position.WhitePawns.Intersects(Square.g7)).IsFalse();

        switch (expectedType)
        {
            case PromotedPieceType.Queen:
                await Assert.That(position.WhiteQueens.Intersects(Square.g8)).IsTrue();
                break;
            case PromotedPieceType.Rook:
                await Assert.That(position.WhiteRooks.Intersects(Square.g8)).IsTrue();
                break;
            case PromotedPieceType.Bishop:
                await Assert.That(position.WhiteBishops.Intersects(Square.g8)).IsTrue();
                break;
            case PromotedPieceType.Knight:
                await Assert.That(position.WhiteKnights.Intersects(Square.g8)).IsTrue();
                break;
        }
    }

    [Test]
    [Arguments("q", PromotedPieceType.Queen)]
    [Arguments("r", PromotedPieceType.Rook)]
    [Arguments("b", PromotedPieceType.Bishop)]
    [Arguments("n", PromotedPieceType.Knight)]
    public async Task MakeMove_PromotionBlack_UpdatesPiece(string promo, PromotedPieceType expectedType)
    {
        const string fen = "3k4/8/8/8/8/8/p7/3K4 b - - 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;
        var move = $"a2a1{promo}";
        game.MakeUciMove(move);

        await Assert.That(position.BlackPawns.Intersects(Square.a2)).IsFalse();

        switch (expectedType)
        {
            case PromotedPieceType.Queen:
                await Assert.That(position.BlackQueens.Intersects(Square.a1)).IsTrue();
                break;
            case PromotedPieceType.Rook:
                await Assert.That(position.BlackRooks.Intersects(Square.a1)).IsTrue();
                break;
            case PromotedPieceType.Bishop:
                await Assert.That(position.BlackBishops.Intersects(Square.a1)).IsTrue();
                break;
            case PromotedPieceType.Knight:
                await Assert.That(position.BlackKnights.Intersects(Square.a1)).IsTrue();
                break;
        }
    }

    [Test]
    public async Task MakeMove_EnPassantWhite_CapturesOpponentPawn()
    {
        const string fen = "4k3/8/8/3Pp3/8/8/8/4K3 w - e6 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;

        game.MakeUciMove("d5e6");

        await Assert.That(position.WhitePawns.Intersects(Square.e6)).IsTrue();
        await Assert.That(position.BlackPawns.Intersects(Square.e5)).IsFalse();
    }

    [Test]
    public async Task MakeMove_EnPassantBlack_CapturesOpponentPawn()
    {
        const string fen = "4k3/8/8/8/3pP3/8/8/4K3 b - e3 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;

        game.MakeUciMove("d4e3");

        await Assert.That(position.BlackPawns & Bitboard.Mask(Square.e3)).IsNotEqualTo(0UL);
        await Assert.That(position.WhitePawns & Bitboard.Mask(Square.e4)).IsEqualTo(0UL);
    }

    [Test]
    public async Task MakeMove_UpdatesFullmoveNumber()
    {
        var game = new Game();
        var position = game.Position;

        game.MakeUciMove("a2a3");

        await Assert.That(position.FullmoveNumber).IsEqualTo(1);

        game.MakeUciMove("a7a6");

        await Assert.That(position.FullmoveNumber).IsEqualTo(2);
    }

    [Test]
    public async Task MakeMove_WhenEnPassantDoesNotResolveKnightCheck_DoesNotMarkEnPassantLegal()
    {
        var game = new Game(Fen.Parse("7k/5N2/8/8/3p4/8/4P3/K7 w - - 0 1"));

        game.MakeUciMove("e2e4");

        await Assert.That(game.Position.EnPassantTarget).IsEqualTo(Square.e3);
        await Assert.That(game.Position.LegalEnPassantTarget).IsEqualTo(Square.None);
        await AssertPositionInternalsAreConsistent(game.Position);
    }

    [Test]
    public async Task MakeMove_WhenCountersAreAtMaximum_DoesNotOverflow()
    {
        var game = new Game(Fen.Parse("7k/8/8/8/8/8/8/K7 b - - 2147483647 2147483647"));

        game.MakeUciMove("h8g8");

        await Assert.That(game.Position.HalfmoveClock).IsEqualTo(int.MaxValue);
        await Assert.That(game.Position.FullmoveNumber).IsEqualTo(int.MaxValue);
    }

    private static async Task AssertPositionInternalsAreConsistent(Position position)
    {
        var setup = position.ToSetup();
        var rebuilt = setup.Build();

        await Assert.That(setup.Validate()).IsEqualTo(PositionValidationError.None);
        await Assert.That(position.WhitePieces).IsEqualTo(rebuilt.WhitePieces);
        await Assert.That(position.BlackPieces).IsEqualTo(rebuilt.BlackPieces);
        await Assert.That(position.AllPieces).IsEqualTo(rebuilt.AllPieces);
        await Assert.That(position.Mailbox).IsEquivalentTo(rebuilt.Mailbox);
        await Assert.That(position.EnPassantState).IsEqualTo(rebuilt.EnPassantState);
        await Assert.That(position.ZobristHash).IsEqualTo(rebuilt.ZobristHash);
    }
}
