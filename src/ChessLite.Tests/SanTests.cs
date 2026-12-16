using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;
using TUnit.Assertions.Enums;

namespace ChessLite.Tests;

public class SanTests
{
    private const string QueenTakesF7GivesCheckFen = "r1bqkbnr/pppp1ppp/2n5/4p2Q/4P3/8/PPPP1PPP/RNB1KBNR w KQkq - 2 3";
    private const string QueenTakesF7GivesMateFen = "r1bqkb1r/pppp1ppp/2n2n2/4p2Q/2B1P3/8/PPPP1PPP/RNB1K1NR w KQkq - 4 4";

    [Test]
    public async Task Format_SimplePawnMove_ReturnsSan()
    {
        var position = new Game().Position;
        var move = GetLegalMove(position, Square.e2, Square.e4);

        var san = San.Format(position, move);

        await Assert.That(san).IsEqualTo("e4");
    }

    [Test]
    public async Task Format_NullMove_ThrowsArgumentException()
    {
        var position = new Game().Position;

        var exception = Assert.Throws<ArgumentException>(() => San.Format(position, Move.NullMove));

        await Assert.That(exception?.ParamName).IsEqualTo("move");
    }

    [Test]
    public async Task Format_Checkmate_AppendsHash()
    {
        var game = new Game();
        game.MakeUciMove("f2f3");
        game.MakeUciMove("e7e5");
        game.MakeUciMove("g2g4");
        var position = game.Position.Clone();
        var move = GetLegalMove(position, Square.d8, Square.h4);

        var san = San.Format(position, move);

        await Assert.That(san).IsEqualTo("Qh4#");
    }

    [Test]
    public async Task Format_CheckThenMateFromAnotherPosition_AppendsEachMovesSuffix()
    {
        var check = Fen.Parse(QueenTakesF7GivesCheckFen);
        var mate = Fen.Parse("rnbqkbnr/pppp1ppp/8/4p3/6P1/5P2/PPPPP2P/RNBQKBNR b KQkq - 0 2");
        var checkMove = GetLegalMove(check, Square.h5, Square.f7);
        var mateMove = GetLegalMove(mate, Square.d8, Square.h4);

        string[] sans = [San.Format(check, checkMove), San.Format(mate, mateMove)];

        await Assert.That(sans).IsEquivalentTo(["Qxf7+", "Qh4#"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Format_CheckingMove_LeavesPositionUnchanged()
    {
        var position = Fen.Parse(QueenTakesF7GivesMateFen);
        var before = position.Clone();
        var move = GetLegalMove(position, Square.h5, Square.f7);

        _ = San.Format(position, move);

        await Assert.That(position).IsEqualTo(before);
        await Assert.That(position.ZobristHash).IsEqualTo(before.ZobristHash);
    }

    [Test]
    [Arguments(QueenTakesF7GivesCheckFen)]
    [Arguments(QueenTakesF7GivesMateFen)]
    public async Task Format_CheckingMoveAfterWarmup_AllocatesOnlyTheResult(string fen)
    {
        var position = Fen.Parse(fen);
        var move = GetLegalMove(position, Square.h5, Square.f7);
        var resultLength = San.Format(position, move).Length;

        var formatBytes = Allocations.FewestBytesPerRun(callsPerRun: 100, () => _ = San.Format(position, move));
        var expectedBytes = Allocations.FewestBytesPerRun(callsPerRun: 100, () => _ = new string('x', resultLength));

        await Assert.That(formatBytes).IsEqualTo(expectedBytes);
    }

    [Test]
    public async Task Format_Castling_ReturnsCastleNotation()
    {
        var game = new Game();
        game.MakeUciMove("g1f3");
        game.MakeUciMove("g8f6");
        game.MakeUciMove("g2g3");
        game.MakeUciMove("g7g6");
        game.MakeUciMove("f1g2");
        game.MakeUciMove("f8g7");
        var position = game.Position.Clone();
        var move = GetLegalMove(position, Square.e1, Square.g1);

        var san = San.Format(position, move);

        await Assert.That(san).IsEqualTo("O-O");
    }

    [Test]
    public async Task Format_Promotion_ReturnsPromotionSuffix()
    {
        var game = new Game();
        game.MakeUciMove("a2a4");
        game.MakeUciMove("h7h5");
        game.MakeUciMove("a4a5");
        game.MakeUciMove("h5h4");
        game.MakeUciMove("a5a6");
        game.MakeUciMove("h4h3");
        game.MakeUciMove("a6b7");
        game.MakeUciMove("h3g2");
        var position = game.Position.Clone();
        var move = GetLegalMove(position, Square.b7, Square.a8, PromotedPieceType.Queen);

        var san = San.Format(position, move);

        await Assert.That(san).IsEqualTo("bxa8=Q");
    }

    [Test]
    public async Task Format_AmbiguousMove_Disambiguates()
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        game.MakeUciMove("e7e5");
        game.MakeUciMove("g1f3");
        game.MakeUciMove("g8f6");
        game.MakeUciMove("f1c4");
        game.MakeUciMove("f8c5");
        game.MakeUciMove("e1g1");
        game.MakeUciMove("e8g8");
        game.MakeUciMove("b1c3");
        game.MakeUciMove("a7a6");
        game.MakeUciMove("d2d3");
        game.MakeUciMove("a6a5");
        game.MakeUciMove("c1d2");
        game.MakeUciMove("a5a4");
        game.MakeUciMove("d1e2");
        game.MakeUciMove("a4a3");
        var position = game.Position.Clone();
        var move = GetLegalMove(position, Square.a1, Square.e1);

        var san = San.Format(position, move);

        await Assert.That(san).IsEqualTo("Rae1");
    }

    [Test]
    [Arguments(Square.c3, "Qcb2")]
    [Arguments(Square.a1, "Q1b2")]
    [Arguments(Square.a3, "Qa3b2")]
    public async Task Format_ThreeQueensReachTheSameSquare_UsesFileThenRankThenBoth(Square from, string expectedSan)
    {
        var position = Fen.Parse("8/8/8/6k1/8/Q1Q5/8/Q6K w - - 0 1");
        var move = GetLegalMove(position, from, Square.b2);

        var san = San.Format(position, move);

        await Assert.That(san).IsEqualTo(expectedSan);
    }

    [Test]
    public async Task FormatLine_FromStartPosition_NumbersWhiteMoves()
    {
        var from = new Game().Position;
        var moves = ParseLine(from, "e2e4", "e7e5", "g1f3");

        var line = San.FormatLine(from, moves);

        await Assert.That(line).IsEqualTo("1. e4 e5 2. Nf3");
    }

    [Test]
    public async Task FormatLine_BlackMovesFirst_NumbersFirstMoveWithEllipsisFromFullmoveNumber()
    {
        var from = Fen.Parse("rnbqkbnr/pppp1ppp/8/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R b KQkq - 1 24");
        var moves = ParseLine(from, "b8c6", "f1b5");

        var line = San.FormatLine(from, moves);

        await Assert.That(line).IsEqualTo("24... Nc6 25. Bb5");
    }

    [Test]
    public async Task FormatLine_MoveGivesCheck_AppendsPlus()
    {
        var from = new Game().Position;
        var moves = ParseLine(from, "e2e4", "f7f6", "d1h5");

        var line = San.FormatLine(from, moves);

        await Assert.That(line).IsEqualTo("1. e4 f6 2. Qh5+");
    }

    [Test]
    public async Task FormatLine_MoveGivesMate_AppendsHash()
    {
        var from = new Game().Position;
        var moves = ParseLine(from, "f2f3", "e7e5", "g2g4", "d8h4");

        var line = San.FormatLine(from, moves);

        await Assert.That(line).IsEqualTo("1. f3 e5 2. g4 Qh4#");
    }

    [Test]
    public async Task FormatLine_EmptyLine_ReturnsEmptyString()
    {
        var line = San.FormatLine(new Game().Position, []);

        await Assert.That(line).IsEqualTo(string.Empty);
    }

    [Test]
    public async Task FormatLine_LeavesFromUnchanged()
    {
        var from = new Game().Position;
        var before = from.Clone();
        var moves = ParseLine(from, "e2e4", "e7e5", "g1f3");

        _ = San.FormatLine(from, moves);

        await Assert.That(from).IsEqualTo(before);
    }

    [Test]
    public async Task FormatLine_NullMove_ThrowsArgumentException()
    {
        var from = new Game().Position;
        var moves = ParseLine(from, "e2e4");

        var exception = Assert.Throws<ArgumentException>(() => San.FormatLine(from, [moves[0], Move.NullMove]));

        await Assert.That(exception?.ParamName).IsEqualTo("moves");
    }

    [Test]
    public async Task FormatLine_LongLine_WritesEveryMove()
    {
        var from = new Game().Position;
        var moves = ParseLine(from, KnightShuffle(fullMoves: 24));

        var line = San.FormatLine(from, moves);

        await Assert.That(line).StartsWith("1. Nf3 Nf6 2. Ng1 Ng8 3. Nf3 Nf6 ");
        await Assert.That(line).EndsWith(" 23. Nf3 Nf6 24. Ng1 Ng8");
    }

    [Test]
    [Arguments(5)]
    [Arguments(24)]
    public async Task FormatLine_AfterWarmup_AllocatesOnlyTheResult(int fullMoves)
    {
        var from = new Game().Position;
        var moves = ParseLine(from, KnightShuffle(fullMoves));
        var resultLength = San.FormatLine(from, moves).Length;

        var formatBytes = Allocations.FewestBytesPerRun(callsPerRun: 100, () => _ = San.FormatLine(from, moves));
        var expectedBytes = Allocations.FewestBytesPerRun(callsPerRun: 100, () => _ = new string('x', resultLength));

        await Assert.That(formatBytes).IsEqualTo(expectedBytes);
    }

    private static string[] KnightShuffle(int fullMoves)
    {
        string[] cycle = ["g1f3", "g8f6", "f3g1", "f6g8"];
        return [.. Enumerable.Range(0, fullMoves * 2).Select(ply => cycle[ply % cycle.Length])];
    }

    private static Move[] ParseLine(Position from, params string[] uciMoves)
    {
        var game = new Game(from);
        var moves = new Move[uciMoves.Length];
        for (var ply = 0; ply < uciMoves.Length; ply++)
        {
            if (!game.Position.TryParseUciMove(uciMoves[ply], out moves[ply]))
            {
                throw new InvalidOperationException($"Expected legal move {uciMoves[ply]} was not found.");
            }

            game.MakeMove(moves[ply]);
        }

        return moves;
    }

    private static Move GetLegalMove(Position position, Square from, Square to, PromotedPieceType promotion = PromotedPieceType.None)
    {
        var game = new Game(position);
        if (game.Position.TryGetLegalMove(from, to, promotion, out var move))
        {
            return move;
        }

        throw new InvalidOperationException("Expected legal move was not found.");
    }
}
