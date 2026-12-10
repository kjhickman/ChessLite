using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class GivesCheckTests
{
    private const string InitialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    [Test]
    [Arguments("8/8/8/3k4/8/8/4P3/K7 w - - 0 1", "e2e4", "e2e3")]
    [Arguments("7k/8/8/8/4p3/3P4/3K4/8 b - - 0 1", "e4e3", "e4d3")]
    [Arguments("8/8/6k1/8/8/5N2/8/K7 w - - 0 1", "f3h4", "f3e1")]
    [Arguments("4k3/8/8/8/8/8/8/K4B2 w - - 0 1", "f1b5", "f1e2")]
    [Arguments("4k3/8/8/8/8/8/8/R6K w - - 0 1", "a1a8", "a1a7")]
    [Arguments("4k3/8/8/8/8/8/8/K2Q4 w - - 0 1", "d1d7", "d1d6")]
    public async Task GivesCheck_WhenMovingEachPiece_DetectsDirectChecks(string fen, string checkingMove, string nonCheckingMove)
    {
        var game = new Game(Fen.Parse(fen));

        await Assert.That(game.Position.GivesCheck(GetLegalMove(game, checkingMove))).IsTrue();
        await Assert.That(game.Position.GivesCheck(GetLegalMove(game, nonCheckingMove))).IsFalse();
    }

    [Test]
    [Arguments("4k3/8/8/8/4N3/8/8/K3R3 w - - 0 1", "e4c3", true)]
    [Arguments("7k/8/8/8/8/2N5/1B6/7K w - - 0 1", "c3b5", true)]
    [Arguments("4k3/8/8/8/4N3/8/8/K3R3 w - - 0 1", "e4f6", true)]
    [Arguments("4k3/8/8/8/8/8/4P3/K3R3 w - - 0 1", "e2e3", false)]
    public async Task GivesCheck_WhenMovingASliderBlocker_UsesPostMoveOccupancy(string fen, string uci, bool expected)
    {
        var game = new Game(Fen.Parse(fen));

        await Assert.That(game.Position.GivesCheck(GetLegalMove(game, uci))).IsEqualTo(expected);
    }

    [Test]
    [Arguments("4k3/P7/8/8/8/8/8/7K w - - 0 1", "a7a8q", "a7a8b")]
    [Arguments("4k3/P7/8/8/8/8/8/7K w - - 0 1", "a7a8r", "a7a8n")]
    [Arguments("8/P7/8/3k4/8/8/8/7K w - - 0 1", "a7a8b", "a7a8r")]
    [Arguments("8/P1k5/8/8/8/8/8/7K w - - 0 1", "a7a8n", "a7a8q")]
    [Arguments("1r2k3/P7/8/8/8/8/8/7K w - - 0 1", "a7b8q", "a7b8b")]
    [Arguments("1r2k3/P7/8/8/8/8/8/7K w - - 0 1", "a7b8r", "a7b8n")]
    [Arguments("1r6/P7/8/4k3/8/8/8/7K w - - 0 1", "a7b8b", "a7b8r")]
    [Arguments("1r6/P2k4/8/8/8/8/8/7K w - - 0 1", "a7b8n", "a7b8q")]
    public async Task GivesCheck_WhenPromoting_UsesThePromotedPiece(string fen, string checkingMove, string nonCheckingMove)
    {
        var game = new Game(Fen.Parse(fen));

        await Assert.That(game.Position.GivesCheck(GetLegalMove(game, checkingMove))).IsTrue();
        await Assert.That(game.Position.GivesCheck(GetLegalMove(game, nonCheckingMove))).IsFalse();
    }

    [Test]
    [Arguments("5k2/8/8/8/8/8/8/R3K2R w KQ - 0 1", "e1g1", "e1c1")]
    [Arguments("3k4/8/8/8/8/8/8/R3K2R w KQ - 0 1", "e1c1", "e1g1")]
    [Arguments("r3k2r/8/8/8/8/8/8/5K2 b kq - 0 1", "e8g8", "e8c8")]
    [Arguments("r3k2r/8/8/8/8/8/8/3K4 b kq - 0 1", "e8c8", "e8g8")]
    public async Task GivesCheck_WhenCastling_DetectsTheRookAttackFromItsNewSquare(string fen, string checkingMove, string nonCheckingMove)
    {
        var game = new Game(Fen.Parse(fen));

        await Assert.That(game.Position.GivesCheck(GetLegalMove(game, checkingMove))).IsTrue();
        await Assert.That(game.Position.GivesCheck(GetLegalMove(game, nonCheckingMove))).IsFalse();
    }

    [Test]
    [Arguments("KingStays", "5k2/8/8/8/8/8/8/6KR w - - 0 1", Square.g1, Square.h1, true)]
    [Arguments("KingStays", "4k3/8/8/8/8/8/8/6KR w - - 0 1", Square.g1, Square.h1, false)]
    [Arguments("RookStays", "3k4/8/8/8/8/8/8/3RK3 w - - 0 1", Square.e1, Square.d1, true)]
    [Arguments("Swap", "5k2/8/8/8/8/8/8/5KR1 w - - 0 1", Square.f1, Square.g1, true)]
    [Arguments("Swap", "4k3/8/8/8/8/8/8/5KR1 w - - 0 1", Square.f1, Square.g1, false)]
    [Arguments("KingLandsOnRookSquare", "4k1r1/8/8/8/8/8/8/5K2 b - - 0 1", Square.e8, Square.g8, true)]
    [Arguments("RookLandsOnKingSquare", "r2k4/8/8/8/8/8/8/3K4 b - - 0 1", Square.d8, Square.a8, true)]
    public async Task GivesCheck_WhenChess960CastleOverlapsItsOwnSquares_MatchesCheckAfterMakingMove(
        string _,
        string fen,
        Square king,
        Square rook,
        bool expected)
    {
        var game = new Game(Chess960.BuildPosition(fen, rook));
        var castle = Move.CreateCastle(king, rook);

        var givesCheck = game.Position.GivesCheck(castle);
        game.MakeMoveUnchecked(castle);

        await Assert.That(givesCheck).IsEqualTo(expected);
        await Assert.That(game.IsInCheck()).IsEqualTo(expected);
    }

    [Test]
    [Arguments("8/2k5/8/3pP3/8/8/8/7K w - d6 0 1", "e5d6", true)]
    [Arguments("8/8/8/R2Pp2k/8/8/8/7K w - e6 0 1", "d5e6", true)]
    [Arguments("7k/8/8/3pP3/8/2B5/8/7K w - d6 0 1", "e5d6", true)]
    [Arguments("8/6K1/8/8/2pP4/8/1b6/7k b - d3 0 1", "c4d3", true)]
    [Arguments("3k4/8/8/3pP3/8/8/8/K2R4 w - d6 0 1", "e5d6", false)]
    public async Task GivesCheck_WhenCapturingEnPassant_UsesBothVacatedSquaresAndTheDestination(string fen, string uci, bool expected)
    {
        var game = new Game(Fen.Parse(fen));

        await Assert.That(game.Position.GivesCheck(GetLegalMove(game, uci))).IsEqualTo(expected);
    }

    [Test]
    public async Task GivesCheck_WhenOpponentIsAlreadyInCheck_DetectsOnlySurvivingAttacks()
    {
        var game = new Game(Fen.ParseSetup("k7/8/8/8/8/8/RN6/7K w - - 0 1").Build());

        await Assert.That(game.Position.GivesCheck(GetLegalMove(game, "b2a4"))).IsFalse();
        await Assert.That(game.Position.GivesCheck(GetLegalMove(game, "b2c4"))).IsTrue();
    }

    [Test]
    public async Task GivesCheck_WhenKingsStartAdjacent_DetectsOnlySurvivingKingAttacks()
    {
        var position = Fen.ParseSetup("8/8/8/8/8/4k3/P3K3/8 w - - 0 1").Build();
        var movePawn = Move.CreateQuiet(Square.a2, Square.a3, PieceType.WhitePawn);
        var moveKing = Move.CreateQuiet(Square.e2, Square.e1, PieceType.WhiteKing);

        await Assert.That(position.GivesCheck(movePawn)).IsTrue();
        await Assert.That(position.GivesCheck(moveKing)).IsFalse();
    }

    [Test]
    public async Task GivesCheck_WhenMoveIsNull_ThrowsArgumentException()
    {
        var position = new Position();

        var exception = Assert.Throws<ArgumentException>(() => position.GivesCheck(Move.NullMove));

        await Assert.That(exception?.ParamName).IsEqualTo("move");
    }

    [Test]
    [Arguments("e2e4", true)]
    [Arguments("e2e3", false)]
    public async Task GameGivesCheck_WithLegalMove_ReturnsWhetherItChecksAndLeavesGameUnchanged(string uci, bool expected)
    {
        var game = new Game(Fen.Parse("8/8/8/3k4/8/8/4P3/K7 w - - 0 1"));
        game.MakeUciMove("a1b1");
        game.MakeUciMove("d5c5");
        game.MakeUciMove("b1a1");
        game.MakeUciMove("c5d5");
        var move = GetLegalMove(game, uci);
        var position = game.Position;
        var fen = Fen.Format(position);
        var hash = position.ZobristHash;
        var history = game.GetMoveHistory().ToArray();
        var repetitionCount = game.GetRepetitionCount();
        var inCheck = game.IsInCheck();

        var givesCheck = game.GivesCheck(move);

        await Assert.That(givesCheck).IsEqualTo(expected);
        await Assert.That(ReferenceEquals(game.Position, position)).IsTrue();
        await Assert.That(Fen.Format(game.Position)).IsEqualTo(fen);
        await Assert.That(game.Position.ZobristHash).IsEqualTo(hash);
        await Assert.That(game.GetMoveHistory().SequenceEqual(history)).IsTrue();
        await Assert.That(game.GetRepetitionCount()).IsEqualTo(repetitionCount);
        await Assert.That(game.IsInCheck()).IsEqualTo(inCheck);
    }

    [Test]
    public async Task GameGivesCheck_WhenMoveIsNull_ThrowsArgumentException()
    {
        var game = new Game();

        var exception = Assert.Throws<ArgumentException>(() => game.GivesCheck(Move.NullMove));

        await Assert.That(exception?.ParamName).IsEqualTo("move");
    }

    [Test]
    [Arguments(InitialFen, "g1f3")]
    [Arguments("4k3/8/8/8/8/8/r7/R3K3 w - - 6 12", "a1a2")]
    [Arguments("4k3/P7/8/8/8/8/8/7K w - - 2 15", "a7a8q")]
    [Arguments("8/6K1/8/8/2pP4/8/1b6/7k b - d3 0 1", "c4d3")]
    [Arguments("5k2/8/8/8/8/8/8/R3K2R w KQ - 9 25", "e1g1")]
    public async Task GivesCheck_ForEachMoveKind_LeavesPositionUnchanged(string fen, string uci)
    {
        var game = new Game(Fen.Parse(fen));
        var position = game.Position;
        var move = GetLegalMove(game, uci);
        var before = position.Clone();
        var fenBefore = Fen.Format(position);

        _ = position.GivesCheck(move);

        await Assert.That(Fen.Format(position)).IsEqualTo(fenBefore);
        await Assert.That(position.ZobristHash).IsEqualTo(before.ZobristHash);
        await Assert.That(position.AllPieces).IsEqualTo(before.AllPieces);
        await Assert.That(position.WhitePieces).IsEqualTo(before.WhitePieces);
        await Assert.That(position.BlackPieces).IsEqualTo(before.BlackPieces);
        await Assert.That(position.WhiteToMove).IsEqualTo(before.WhiteToMove);
        await Assert.That(position.HalfmoveClock).IsEqualTo(before.HalfmoveClock);
        await Assert.That(position.FullmoveNumber).IsEqualTo(before.FullmoveNumber);
        await Assert.That(position.LegalEnPassantTarget).IsEqualTo(before.LegalEnPassantTarget);
        foreach (var piece in Enum.GetValues<PieceType>())
        {
            if (piece != PieceType.None)
            {
                await Assert.That(position.GetPieceBitboard(piece)).IsEqualTo(before.GetPieceBitboard(piece));
            }
        }
        for (var i = 0; i < 64; i++)
        {
            var square = (Square)i;
            await Assert.That(position.PieceAt(square)).IsEqualTo(before.PieceAt(square));
        }
    }

    [Test]
    [Arguments(InitialFen, 3)]
    [Arguments("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 2)]
    [Arguments("1r2k3/P1P3P1/8/8/8/8/1p2p2p/4K1R1 w - - 0 1", 2)]
    [Arguments("8/8/8/R2Pp2k/8/8/8/7K w - e6 0 1", 3)]
    [Arguments("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", 2)]
    [Arguments("4k3/8/8/8/8/8/8/K3R3 b - - 0 1", 3)]
    public async Task GivesCheck_ForEveryMoveInPerftTree_MatchesCheckAfterMakingMove(string fen, int depth)
    {
        var game = new Game(Fen.Parse(fen));
        var mismatches = new List<string>();

        var movesChecked = Walk(game, depth, mismatches);

        await Assert.That(movesChecked).IsGreaterThan(0);
        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task GivesCheck_AfterWarmup_DoesNotAllocate()
    {
        var game = new Game(Fen.Parse("r3k3/1P6/8/3pP3/8/8/8/R3K2R w KQ d6 0 1"));
        Span<Move> moves = stackalloc Move[218];
        var legalMoves = moves[..game.WriteLegalMoves(moves)];
        _ = CountCheckingMoves(game.Position, legalMoves);

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var checkingMoves = CountCheckingMoves(game.Position, legalMoves);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(checkingMoves).IsGreaterThan(0);
    }

    [Test]
    public async Task GameGivesCheck_AfterWarmup_DoesNotAllocate()
    {
        var game = new Game(Fen.Parse("8/8/8/3k4/8/8/4P3/K7 w - - 0 1"));
        var move = GetLegalMove(game, "e2e4");
        _ = game.GivesCheck(move);

        const int iterations = 1_000;
        var checkingMoves = 0;
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
        {
            if (game.GivesCheck(move))
            {
                checkingMoves++;
            }
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(checkingMoves).IsEqualTo(iterations);
    }

    private static Move GetLegalMove(Game game, string uci) =>
        game.GetLegalMoves().Single(move => move.ToString() == uci);

    private static int Walk(Game game, int depth, List<string> mismatches)
    {
        Span<Move> moves = stackalloc Move[218];
        var moveCount = game.WriteLegalMoves(moves);
        var movesChecked = moveCount;

        foreach (var move in moves[..moveCount])
        {
            var actual = game.Position.GivesCheck(move);
            game.MakeMoveUnchecked(move);
            var expected = game.IsInCheck();
            if (depth > 0)
            {
                movesChecked += Walk(game, depth - 1, mismatches);
            }
            game.UndoMove();

            if (actual != expected)
            {
                mismatches.Add($"{Fen.Format(game.Position)} {move}: expected {expected}, got {actual}");
            }
        }

        return movesChecked;
    }

    private static int CountCheckingMoves(Position position, ReadOnlySpan<Move> moves)
    {
        var count = 0;
        for (var i = 0; i < 1_000; i++)
        {
            foreach (var move in moves)
            {
                if (position.GivesCheck(move))
                {
                    count++;
                }
            }
        }

        return count;
    }
}
