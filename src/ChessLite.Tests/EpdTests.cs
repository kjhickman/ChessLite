using ChessLite.Parsing;

namespace ChessLite.Tests;

public class EpdTests
{
    private const string AfterE4 = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq -";

    [Test]
    public async Task Parse_FourFieldsWithoutOperations_ReturnsDefaultClocksAndNoOperations()
    {
        var record = Epd.Parse(AfterE4);

        await Assert.That(Fen.Format(record.Position)).IsEqualTo($"{AfterE4} 0 1");
        await Assert.That(record.Operations.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Parse_LineWithOperations_ReturnsUnquotedOperands()
    {
        var record = Epd.Parse($"{AfterE4} hmvc 0; fmvn 1; c0 \"open\";");

        await Assert.That(record.Operations.Count).IsEqualTo(3);
        await Assert.That(record.Operations["hmvc"]).IsEqualTo("0");
        await Assert.That(record.Operations["fmvn"]).IsEqualTo("1");
        await Assert.That(record.Operations["c0"]).IsEqualTo("open");
        await Assert.That(record.Position.SideToMove).IsEqualTo(PlayerColor.Black);
    }

    [Test]
    public async Task Parse_HmvcAndFmvn_SetsPositionClocks()
    {
        var record = Epd.Parse($"{AfterE4} hmvc 5; fmvn 12;");

        await Assert.That(record.Position.HalfmoveClock).IsEqualTo(5);
        await Assert.That(record.Position.FullmoveNumber).IsEqualTo(12);
        await Assert.That(record.Operations["hmvc"]).IsEqualTo("5");
        await Assert.That(record.Operations["fmvn"]).IsEqualTo("12");
    }

    [Test]
    public async Task Parse_SemicolonInsideQuotedOperand_DoesNotEndOperation()
    {
        var record = Epd.Parse($"{AfterE4} c0 \"Sicilian; Najdorf\"; id \"\\\"x\\\\y\\\"\";");

        await Assert.That(record.Operations.Count).IsEqualTo(2);
        await Assert.That(record.Operations["c0"]).IsEqualTo("Sicilian; Najdorf");
        await Assert.That(record.Operations["id"]).IsEqualTo("\"x\\y\"");
    }

    [Test]
    public async Task Parse_SeveralOperands_JoinsThemWithOneSpace()
    {
        var record = Epd.Parse($"{AfterE4} bm  Nf6   e5 \"c 5\";");

        await Assert.That(record.Operations["bm"]).IsEqualTo("Nf6 e5 c 5");
    }

    [Test]
    public async Task Parse_OperationsLongerThan256Characters_ReturnsEveryOperand()
    {
        var comment = string.Join(' ', Enumerable.Repeat("long", 80));
        var principalVariation = string.Join(' ', Enumerable.Repeat("Nf6 Nf3", 40));

        var record = Epd.Parse($"{AfterE4} c0 \"{comment}\"; pv {principalVariation}; id \"x\";");

        await Assert.That(record.Operations["c0"]).IsEqualTo(comment);
        await Assert.That(record.Operations["pv"]).IsEqualTo(principalVariation);
        await Assert.That(record.Operations["id"]).IsEqualTo("x");
    }

    [Test]
    public async Task Parse_OperationWithoutOperands_MapsToEmptyString()
    {
        var record = Epd.Parse($"{AfterE4} noop; id \"a\";");

        await Assert.That(record.Operations["noop"]).IsEqualTo(string.Empty);
        await Assert.That(record.Operations["id"]).IsEqualTo("a");
    }

    [Test]
    public async Task Parse_MissingFinalSemicolon_AcceptsLastOperation()
    {
        var record = Epd.Parse($"{AfterE4} hmvc 2; fmvn 7");

        await Assert.That(record.Operations["fmvn"]).IsEqualTo("7");
        await Assert.That(record.Position.FullmoveNumber).IsEqualTo(7);
    }

    [Test]
    [Arguments("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR x KQkq - id \"a\";", "has an invalid side to move")]
    [Arguments("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e9 id \"a\";", "has an invalid en passant target")]
    public async Task Parse_InvalidBoardField_ThrowsFormatExceptionNamingTheField(string epd, string reason)
    {
        var exception = Assert.Throws<FormatException>(() => Epd.Parse(epd));

        await Assert.That(exception.Message).IsEqualTo($"EPD '{epd}' {reason}.");
    }

    [Test]
    public async Task Parse_RepeatedOpcode_Throws()
    {
        var exception = Assert.Throws<FormatException>(() => Epd.Parse($"{AfterE4} id \"a\"; id \"b\";"));

        await Assert.That(exception.Message).Contains("repeats an opcode");
    }

    [Test]
    [Arguments("hmvc x;", "halfmove clock")]
    [Arguments("hmvc 1 2;", "halfmove clock")]
    [Arguments("hmvc;", "halfmove clock")]
    [Arguments("fmvn 1.5;", "fullmove number")]
    public async Task Parse_NonIntegerHmvc_Throws(string operations, string field)
    {
        var exception = Assert.Throws<FormatException>(() => Epd.Parse($"{AfterE4} {operations}"));

        await Assert.That(exception.Message).Contains(field);
    }

    [Test]
    [Arguments("c-0 \"a\";", "invalid operation")]
    [Arguments("id; ; c0 \"a\";", "invalid operation")]
    [Arguments("id \"a\"x;", "invalid operation")]
    [Arguments("hmvc 0; 0 1", "invalid operation")]
    [Arguments("0 1 hmvc 0;", "text after the fullmove number")]
    public async Task Parse_InvalidOpcode_Throws(string operations, string reason)
    {
        var exception = Assert.Throws<FormatException>(() => Epd.Parse($"{AfterE4} {operations}"));

        await Assert.That(exception.Message).Contains(reason);
    }

    [Test]
    public async Task Parse_EnPassantWithNonZeroHmvc_ThrowsPositionValidationException()
    {
        const string line = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 hmvc 3;";

        var exception = Assert.Throws<PositionValidationException>(() => Epd.Parse(line));

        await Assert.That(exception?.Errors).IsEqualTo(PositionValidationError.InvalidEnPassantTarget);
    }

    [Test]
    [Arguments("id \"unterminated;")]
    [Arguments("id \"broken\nline\";")]
    public async Task TryParse_UnterminatedQuotedOperand_ReturnsFalseAndNull(string operations)
    {
        var parsed = Epd.TryParse($"{AfterE4} {operations}", out var record);

        await Assert.That(parsed).IsFalse();
        await Assert.That(record).IsNull();
    }

    [Test]
    public async Task TryParse_UnrecognizedEscapeInQuotedOperand_KeepsTheBackslash()
    {
        var parsed = Epd.TryParse($"{AfterE4} id \"C:\\games\";", out var record);

        await Assert.That(parsed).IsTrue();
        await Assert.That(record!.Operations["id"]).IsEqualTo("C:\\games");
    }

    [Test]
    public async Task TryParse_BackslashBeforeClosingQuote_EscapesItAndLeavesTheOperandUnterminated()
    {
        var parsed = Epd.TryParse($"{AfterE4} id \"C:\\\";", out var record);

        await Assert.That(parsed).IsFalse();
        await Assert.That(record).IsNull();
    }

    [Test]
    public async Task TryParse_StructurallyInvalidSetup_ReturnsFalseWithoutThrowing()
    {
        var parsed = Epd.TryParse("8/8/8/8/8/8/8/8 w - - hmvc 0;", out var record);

        await Assert.That(parsed).IsFalse();
        await Assert.That(record).IsNull();
    }

    [Test]
    [Arguments("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1")]
    [Arguments("8/5k2/3p4/1p1Pp2p/pP2Pp1P/P4P1K/8/8 b - - 99 50")]
    [Arguments("8/8/8/8/8/8/4K3/7k w - - 7")]
    public async Task Parse_FenWithClockFields_MatchesFenParse(string fen)
    {
        var record = Epd.Parse(fen);

        await Assert.That(Fen.Format(record.Position)).IsEqualTo(Fen.Format(Fen.Parse(fen)));
        await Assert.That(record.Operations.Count).IsEqualTo(0);
    }

    [Test]
    [Arguments("rkrnnqbb/pppppppp/8/8/8/8/PPPPPPPP/BBQNNRKR w HFca - id \"dfrc\";")]
    [Arguments("rkrnnqbb/pppppppp/8/8/8/8/PPPPPPPP/BBQNNRKR w KQkq - id \"dfrc\";")]
    public async Task Parse_Chess960CastlingRights_ResolvesTheCastlingRooks(string epd)
    {
        var position = Epd.Parse(epd).Position;

        await Assert.That((position.WhiteKingsideRook, position.WhiteQueensideRook, position.BlackKingsideRook, position.BlackQueensideRook))
            .IsEqualTo((Square.h1, Square.f1, Square.c8, Square.a8));
    }
}
