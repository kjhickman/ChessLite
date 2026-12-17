using System.Collections.Immutable;
using ChessLite.Parsing;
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

    [Test]
    [Arguments(KnownFens.Initial)]
    [Arguments(KnownFens.Kiwipete)]
    [Arguments(KnownFens.CpwPosition3)]
    [Arguments(KnownFens.CpwPosition4)]
    [Arguments(KnownFens.CpwPosition5)]
    [Arguments("rnbqkbnr/pppp1ppp/8/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R b KQkq - 1 24")]
    [Arguments("bqnbrkrn/pppppppp/8/8/8/8/PPPPPPPP/BQNBRKRN w GEge - 0 1")]
    public async Task TryParseLine_FormattedRandomLines_ReturnsTheMoves(string fen)
    {
        var from = Fen.Parse(fen);
        var random = new Random(110);
        var mismatches = new List<string>();

        for (var line = 0; line < 50; line++)
        {
            var moves = RandomLine(from, random, maxPlies: 60);
            var text = San.FormatLine(from, moves);
            if (!San.TryParseLine(from, text, out var parsed) || !parsed.SequenceEqual(moves))
            {
                mismatches.Add(text);
            }
        }

        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task TryParseLine_Chess960LineWhereEachSideCastles_ReturnsTheMoves()
    {
        var from = Fen.Parse("rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1");
        var moves = ParseChess960Line(from, "b1a1", "b8h8");
        var text = San.FormatLine(from, moves);

        var parsed = San.TryParseLine(from, text, out var parsedMoves);

        await Assert.That(text).IsEqualTo("1. O-O-O O-O");
        await Assert.That(parsed).IsTrue();
        await Assert.That(parsedMoves).IsEquivalentTo(moves, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("1. e4 e5 2. Nf3")]
    [Arguments("e4 e5 Nf3")]
    [Arguments("1.e4 e5 2.Nf3")]
    [Arguments("1. e4 1... e5 2. Nf3")]
    [Arguments("  1. e4\ne5\t2. Nf3  ")]
    public async Task TryParseLine_StartPosition_ReadsWithOrWithoutMoveNumbers(string text)
    {
        var from = new Game().Position;

        var parsed = San.TryParseLine(from, text, out var moves);

        await Assert.That(parsed).IsTrue();
        await Assert.That(moves.Select(move => Uci.Format(move, chess960: false))).IsEquivalentTo(["e2e4", "e7e5", "g1f3"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task TryParseLine_BlackToMoveAtFullmoveNumber_ReadsNumberedLine()
    {
        var from = Fen.Parse("rnbqkbnr/pppp1ppp/8/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R b KQkq - 1 24");

        var parsed = San.TryParseLine(from, "24... Nc6 25. Bb5", out var moves);

        await Assert.That(parsed).IsTrue();
        await Assert.That(moves).IsEquivalentTo(ParseLine(from, "b8c6", "f1b5"), CollectionOrdering.Matching);
    }

    [Test]
    public async Task TryParseLine_SameTextWithWhiteToMove_ReturnsFalse()
    {
        var from = Fen.Parse("r1bqkbnr/pppp1ppp/2n5/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 2 24");

        var parsed = San.TryParseLine(from, "24... Nc6 25. Bb5", out var moves);

        await Assert.That(parsed).IsFalse();
        await Assert.That(moves.IsDefault).IsFalse();
        await Assert.That(moves).IsEmpty();
    }

    [Test]
    [Arguments("IllegalMove", "1. e4 e4")]
    [Arguments("UnknownToken", "1. e4 xyz")]
    [Arguments("WrongNumber", "2. e4")]
    [Arguments("WrongNumberLater", "1. e4 e5 3. Nf3")]
    [Arguments("BlackNumberForWhite", "1... e4")]
    [Arguments("WhiteNumberForBlack", "1. e4 1. e5")]
    [Arguments("TwoDotNumber", "1.. e4")]
    [Arguments("NumberWithoutMove", "1. e4 e5 2.")]
    [Arguments("TwoNumbers", "1. 1. e4")]
    [Arguments("BareNumber", "1 e4")]
    [Arguments("Comment", "1. e4 {best} e5")]
    [Arguments("Variation", "1. e4 (1. d4) e5")]
    [Arguments("Nag", "1. e4 $1 e5")]
    [Arguments("Result", "1. e4 e5 1-0")]
    [Arguments("UnknownResult", "1. e4 *")]
    [Arguments("NullMove", "1. e4 --")]
    public async Task TryParseLine_InvalidLine_ReturnsFalseAndEmptyMoves(string _, string text)
    {
        var parsed = San.TryParseLine(new Game().Position, text, out var moves);

        await Assert.That(parsed).IsFalse();
        await Assert.That(moves.IsDefault).IsFalse();
        await Assert.That(moves).IsEmpty();
    }

    [Test]
    [Arguments("")]
    [Arguments("   \n ")]
    public async Task TryParseLine_EmptyLine_ReturnsTrueWithNoMoves(string text)
    {
        var parsed = San.TryParseLine(new Game().Position, text, out var moves);

        await Assert.That(parsed).IsTrue();
        await Assert.That(moves.IsDefault).IsFalse();
        await Assert.That(moves).IsEmpty();
    }

    [Test]
    [Arguments("1. e4 e5 2. Nf3")]
    [Arguments("1. e4 e5 2. Nf6")]
    public async Task TryParseLine_LeavesFromUnchanged(string text)
    {
        var from = new Game().Position;
        var before = from.Clone();

        _ = San.TryParseLine(from, text, out _);

        await Assert.That(from).IsEqualTo(before);
    }

    [Test]
    [Arguments(5)]
    [Arguments(24)]
    public async Task TryParseLine_AfterWarmup_AllocatesOnlyTheResult(int fullMoves)
    {
        var from = new Game().Position;
        var moves = ParseLine(from, KnightShuffle(fullMoves));
        var line = San.FormatLine(from, moves);

        var parseBytes = Allocations.FewestBytesPerRun(callsPerRun: 100, () => San.TryParseLine(from, line, out _));
        var expectedBytes = Allocations.FewestBytesPerRun(callsPerRun: 100, () => _ = ImmutableArray.Create(moves));

        await Assert.That(parseBytes).IsEqualTo(expectedBytes);
    }

    [Test]
    public async Task TryParseLine_NullPosition_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => San.TryParseLine(null!, "1. e4", out _));

        await Assert.That(exception?.ParamName).IsEqualTo("from");
    }

    private static Move[] RandomLine(Position from, Random random, int maxPlies)
    {
        var game = new Game(from);
        var moves = new List<Move>();
        var plies = random.Next(maxPlies + 1);
        while (moves.Count < plies)
        {
            var legalMoves = game.Position.GetLegalMoves();
            if (legalMoves.Length == 0)
            {
                break;
            }

            var move = legalMoves[random.Next(legalMoves.Length)];
            game.MakeMove(move);
            moves.Add(move);
        }

        return [.. moves];
    }

    private static string[] KnightShuffle(int fullMoves)
    {
        string[] cycle = ["g1f3", "g8f6", "f3g1", "f6g8"];
        return [.. Enumerable.Range(0, fullMoves * 2).Select(ply => cycle[ply % cycle.Length])];
    }

    private static Move[] ParseLine(Position from, params string[] uciMoves) => ParseLine(from, chess960: false, uciMoves);

    private static Move[] ParseChess960Line(Position from, params string[] uciMoves) => ParseLine(from, chess960: true, uciMoves);

    private static Move[] ParseLine(Position from, bool chess960, string[] uciMoves)
    {
        var game = new Game(from);
        var moves = new Move[uciMoves.Length];
        for (var ply = 0; ply < uciMoves.Length; ply++)
        {
            if (!game.Position.TryParseUciMove(uciMoves[ply], chess960, out moves[ply]))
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
