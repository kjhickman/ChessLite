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
    [Arguments("StartingPosition", "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1")]
    [Arguments("ComplexMiddlegame", "r1bqkb1r/pppp1ppp/2n2n2/1B2p3/4P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4")]
    [Arguments("OpenPosition", "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1")]
    [Arguments("PromotionPosition", "8/P6k/8/8/8/8/6Kp/8 w - - 0 1")]
    [Arguments("EnPassantPosition", "8/8/8/8/3pP3/8/8/4K2k b - e3 0 1")]
    public async Task MakeMove_AllLegalMoves_MoverAttackCacheMatchesFullRecompute(string _, string fen)
    {
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;

        var moves = new Move[218];
        var moveCount = game.WriteLegalMoves(moves);

        for (var i = 0; i < moveCount; i++)
        {
            var movedByWhite = position.WhiteToMove;
            game.MakeMoveUnchecked(moves[i]);

            var expected = position.Clone();
            expected.UpdateAttacks();

            if (movedByWhite)
            {
                await Assert.That(position.WhiteAttacks).IsEqualTo(expected.WhiteAttacks);
                await Assert.That(position.WhiteAttacksWithoutBlackKing).IsEqualTo(expected.WhiteAttacksWithoutBlackKing);
            }
            else
            {
                await Assert.That(position.BlackAttacks).IsEqualTo(expected.BlackAttacks);
                await Assert.That(position.BlackAttacksWithoutWhiteKing).IsEqualTo(expected.BlackAttacksWithoutWhiteKing);
            }

            game.UndoMove();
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
        // Set up a position with only the white king on e1 and a white rook on h1
        const string fen = "3k4/8/8/8/8/8/8/4K2R w K - 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;

        // White castling kingside (e1→g1)
        game.MakeUciMove("e1g1");

        // After castling, the king should be on g1 and the rook on f1
        await Assert.That(position.WhiteKing.GetFirstSquare()).IsEqualTo(Square.g1);
        await Assert.That(position.WhiteRooks).IsEqualTo(Bitboard.Mask(Square.f1));
        await Assert.That(position.CastlingRights).IsEqualTo(CastlingRights.None);
    }

    [Test]
    public async Task MakeMove_CastlingQueensideWhite_UpdatesKingAndRookPositions()
    {
        // Set up a position with the white king on e1 and a white rook on a1
        const string fen = "3k4/8/8/8/8/8/8/R3K3 w Q - 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;

        // White queenside castling (e1→c1)
        game.MakeUciMove("e1c1");

        // After castling, the king should be on c1 and the rook should move from a1 to d1
        await Assert.That(position.WhiteKing.GetFirstSquare()).IsEqualTo(Square.c1);
        await Assert.That(position.WhiteRooks).IsEqualTo(Bitboard.Mask(Square.d1));
        await Assert.That(position.CastlingRights).IsEqualTo(CastlingRights.None);
    }

    [Test]
    public async Task MakeMove_CastlingKingsideBlack_UpdatesKingAndRookPositions()
    {
        // Set up a position with the black king on e8 and a black rook on h8.
        const string fen = "4k2r/8/8/8/8/8/8/4K3 b k - 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;

        // Black kingside castling: e8 -> g8.
        game.MakeUciMove("e8g8");

        // After castling, the king should be on g8 and the rook on f8.
        await Assert.That(position.BlackKing.GetFirstSquare()).IsEqualTo(Square.g8);
        await Assert.That(position.BlackRooks).IsEqualTo(Bitboard.Mask(Square.f8));
        await Assert.That(position.CastlingRights).IsEqualTo(CastlingRights.None);
    }

    [Test]
    public async Task MakeMove_CastlingQueensideBlack_UpdatesKingAndRookPositions()
    {
        // Set up a position with the black king on e8 and a black rook on a8.
        const string fen = "r3k3/8/8/8/8/8/8/4K3 b q - 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;

        // Black queenside castling: e8 -> c8.
        game.MakeUciMove("e8c8");

        // After castling, the king should be on c8 and the rook on d8.
        await Assert.That(position.BlackKing).IsEqualTo(Bitboard.Mask(Square.c8));
        await Assert.That(position.BlackRooks).IsEqualTo(Bitboard.Mask(Square.d8));
        await Assert.That(position.CastlingRights).IsEqualTo(CastlingRights.None);
    }

    [Test]
    public async Task MakeMove_DoublePawnPushWhite_SetsEnPassantTarget()
    {
        // Using the standard starting position:
        // A double pawn push from e2 to e4 should set the en passant target to e3.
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
        // In the standard starting position white moves first.
        // After a dummy white move, black pawn from e7 can move to e5.
        // The double pawn push should set the en passant target to e6.
        var game = new Game();
        var position = game.Position;
        game.MakeUciMove("a2a3"); // White makes a non-interfering move.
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
        // Create a position with a white pawn on g7 (ready to promote) and a black king.
        const string fen = "3k4/6P1/8/8/8/8/8/3K4 w - - 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;
        var move = $"g7g8{promo}";
        game.MakeUciMove(move);

        // The pawn should be removed from g7 and the promoted piece placed on g8.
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
        // Create a position with a black pawn on a2 (ready to promote) and a white king.
        const string fen = "3k4/8/8/8/8/8/p7/3K4 b - - 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;
        var move = $"a2a1{promo}";
        game.MakeUciMove(move);

        // The pawn should be removed from a2 and the promoted piece placed on a1.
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
        // Set up a position where a white pawn on d5 can capture en passant a black pawn on e5
        const string fen = "4k3/8/8/3Pp3/8/8/8/4K3 w - e6 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;

        // White en passant move: d5 -> e6
        game.MakeUciMove("d5e6");

        // After en passant, the white pawn should now be on e6
        // and the black pawn on e5 should be captured.
        await Assert.That(position.WhitePawns.Intersects(Square.e6)).IsTrue();
        await Assert.That(position.BlackPawns.Intersects(Square.e5)).IsFalse();
    }

    [Test]
    public async Task MakeMove_EnPassantBlack_CapturesOpponentPawn()
    {
        // Set up a position where a black pawn on d4 can capture en passant a white pawn on e4.
        const string fen = "4k3/8/8/8/3pP3/8/8/4K3 b - e3 0 1";
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;

        // Black en passant move: d4 -> e3.
        game.MakeUciMove("d4e3");

        // After en passant, the black pawn should now be on e3
        // and the white pawn on e4 should be captured.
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
        await Assert.That(position.WhiteAttacks).IsEqualTo(rebuilt.WhiteAttacks);
        await Assert.That(position.WhiteAttacksWithoutBlackKing).IsEqualTo(rebuilt.WhiteAttacksWithoutBlackKing);
        await Assert.That(position.BlackAttacks).IsEqualTo(rebuilt.BlackAttacks);
        await Assert.That(position.BlackAttacksWithoutWhiteKing).IsEqualTo(rebuilt.BlackAttacksWithoutWhiteKing);
        await Assert.That(position.EnPassantState).IsEqualTo(rebuilt.EnPassantState);
        await Assert.That(position.ZobristHash).IsEqualTo(rebuilt.ZobristHash);
    }
}
