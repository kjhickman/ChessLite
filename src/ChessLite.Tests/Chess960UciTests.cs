using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class Chess960UciTests
{
    private const string OrthodoxRooks = "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1";
    private const string KingOnB1 = "rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1";
    private const string KingOnG1 = "1r4kr/pppppppp/8/8/8/8/PPPPPPPP/1R4KR w HBhb - 0 1";

    [Test]
    [Arguments(Square.e1, Square.h1, "e1g1", "e1h1")]
    [Arguments(Square.e1, Square.a1, "e1c1", "e1a1")]
    [Arguments(Square.e8, Square.h8, "e8g8", "e8h8")]
    [Arguments(Square.b1, Square.a1, "b1c1", "b1a1")]
    [Arguments(Square.b1, Square.h1, "b1g1", "b1h1")]
    [Arguments(Square.g1, Square.h1, "g1g1", "g1h1")]
    [Arguments(Square.e1, Square.g1, "e1g1", "e1g1")]
    [Arguments(Square.c8, Square.a8, "c8c8", "c8a8")]
    public async Task Format_Castle_WritesTheKingDestinationOrTheRookSquare(
        Square king,
        Square rook,
        string expectedStandard,
        string expectedChess960)
    {
        var castle = Move.CreateCastle(king, rook);

        await Assert.That(Uci.Format(castle, chess960: false)).IsEqualTo(expectedStandard);
        await Assert.That(Uci.Format(castle, chess960: true)).IsEqualTo(expectedChess960);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Format_NonCastle_WritesTheSameInBothModes(bool chess960)
    {
        Move[] moves =
        [
            Move.CreateDoublePawnPush(Square.e2, Square.e4, PieceType.WhitePawn),
            Move.CreatePromotion(Square.e7, Square.e8, PieceType.WhitePawn, PromotedPieceType.Queen),
            Move.CreatePromotion(Square.a7, Square.b8, PieceType.WhitePawn, PieceType.BlackKnight, PromotedPieceType.Knight),
            Move.CreateEnPassant(Square.e5, Square.d6, isWhite: true),
            Move.CreateQuiet(Square.b1, Square.c1, PieceType.WhiteKing),
        ];

        var written = string.Join(' ', moves.Select(move => Uci.Format(move, chess960)));

        await Assert.That(written).IsEqualTo("e2e4 e7e8q a7b8n e5d6 b1c1");
    }

    [Test]
    [Arguments("CastlePathBlocked", "4k3/8/8/8/8/8/8/4KB1R w H - 0 1", "e1h1")]
    [Arguments("OuterRookWithoutTheRight", "4k3/8/8/8/8/8/8/4K1RR w G - 0 1", "e1h1")]
    [Arguments("PromotionLetter", OrthodoxRooks, "e1h1q")]
    public async Task TryParseUciMove_Chess960KingOntoARookItCannotCastleWith_ReturnsFalseAndNullMove(
        string _,
        string fen,
        string uci)
    {
        var game = new Game(Fen.Parse(fen));

        var found = game.TryParseUciMove(uci, chess960: true, out var move);

        await Assert.That(found).IsFalse();
        await Assert.That(move).IsEqualTo(Move.NullMove);
    }

    [Test]
    public async Task MakeUciMove_Chess960Castle_PlaysTheCastle()
    {
        var game = new Game(Fen.Parse(KingOnB1));

        game.MakeUciMove("b1a1", chess960: true);

        await Assert.That(Fen.Format(game)).IsEqualTo("rk5r/pppppppp/8/8/8/8/PPPPPPPP/2KR3R b kq - 1 1");
        await Assert.That(game.GetMoveHistory().Single()).IsEqualTo(Move.CreateCastle(Square.b1, Square.a1));
    }

    [Test]
    public async Task MakeUciMove_Chess960CastleWithDelta_ReportsTheCastlesDelta()
    {
        var game = new Game(Fen.Parse(KingOnG1));
        var expected = new Game(Fen.Parse(KingOnG1));
        expected.MakeMove(Move.CreateCastle(Square.g1, Square.h1), out var expectedDelta);

        game.MakeUciMove("g1h1", chess960: true, out var delta);

        await Assert.That(delta).IsEqualTo(expectedDelta);
        await Assert.That(game.Position.ZobristHash).IsEqualTo(expected.Position.ZobristHash);
    }

    [Test]
    [Arguments("e1g1", true)]
    [Arguments("e1h1", false)]
    public async Task MakeUciMove_CastleInTheOtherModesNotation_ThrowsAndLeavesTheGameUnchanged(string uci, bool chess960)
    {
        var game = new Game(Fen.Parse(OrthodoxRooks));

        var exception = Assert.Throws<ArgumentException>(() => game.MakeUciMove(uci, chess960));
        var exceptionWithDelta = Assert.Throws<ArgumentException>(() => game.MakeUciMove(uci, chess960, out _));

        await Assert.That(exception).IsNotNull();
        await Assert.That(exceptionWithDelta).IsNotNull();
        await Assert.That(Fen.Format(game)).IsEqualTo(OrthodoxRooks);
        await Assert.That(game.GetMoveHistory()).IsEmpty();
    }

    [Test]
    [MethodDataSource(typeof(Chess960PerftCase), nameof(Chess960PerftCase.All))]
    public async Task TryParseUciMove_EveryMoveToDepthTwoOfAReferencePosition_RoundTripsInEachMode(
        Chess960PerftCase reference)
    {
        var mismatches = new List<string>();

        CollectRoundTripMismatches(new Game(Fen.Parse(reference.Fen)), depth: 2, mismatches);

        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task TryParseUciMove_Chess960AfterWarmup_DoesNotAllocate()
    {
        var game = new Game(Fen.Parse(KingOnB1));
        string[] tokens = ["b1a1", "b1h1", "b1c1", "b1g1", "e2e4", "a1a2", "garbage"];
        _ = CountParsedChess960Moves(game, tokens);

        const int iterations = 1_000;
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var found = 0;
        for (var i = 0; i < iterations; i++)
        {
            found += CountParsedChess960Moves(game, tokens);
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(found).IsEqualTo(4 * iterations);
    }

    private static void CollectRoundTripMismatches(Game game, int depth, List<string> mismatches)
    {
        Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        foreach (var move in moves[..game.WriteLegalMoves(moves)])
        {
            var standard = Uci.Format(move, chess960: false);
            var chess960 = Uci.Format(move, chess960: true);
            var standardNamesTheMove = !move.IsCastleAmbiguousBySquares;

            if (ParsesTo(game, standard, chess960: false, move) != standardNamesTheMove
                || !ParsesTo(game, chess960, chess960: true, move)
                || (standard != chess960 && (ParsesToACastle(game, standard, chess960: true)
                    || ParsesToACastle(game, chess960, chess960: false))))
            {
                mismatches.Add($"{Fen.Format(game.Position)} {standard} {chess960}");
            }

            if (depth > 1)
            {
                game.MakeMoveUnchecked(move);
                CollectRoundTripMismatches(game, depth - 1, mismatches);
                game.UndoMove();
            }
        }
    }

    private static bool ParsesTo(Game game, string uci, bool chess960, Move expected)
    {
        return game.TryParseUciMove(uci, chess960, out var parsed) && parsed == expected;
    }

    private static bool ParsesToACastle(Game game, string uci, bool chess960)
    {
        return game.TryParseUciMove(uci, chess960, out var parsed)
            && parsed.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle;
    }

    private static int CountParsedChess960Moves(Game game, string[] tokens)
    {
        var found = 0;
        foreach (var token in tokens)
        {
            if (game.TryParseUciMove(token, chess960: true, out _))
            {
                found++;
            }
        }

        return found;
    }
}
