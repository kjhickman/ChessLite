using ChessLite.Parsing;

namespace ChessLite.Tests;

public class FenInputPolicyTests
{
    private const string Board = "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR";
    private const string StartAfterE4 = Board + " b KQkq - 0 1";

    [Test]
    [Arguments("3 12", 3, 12)]
    [Arguments("007 012", 7, 12)]
    [Arguments("0", 0, 1)]
    [Arguments("", 0, 1)]
    public async Task TryParseBuilder_UnsignedAsciiClocks_AreAccepted(string clocks, int halfmoveClock, int fullmoveNumber)
    {
        var parsed = Fen.TryParseBuilder($"{Board} b KQkq - {clocks}", out var builder);

        await Assert.That(parsed).IsTrue();
        await Assert.That(builder!.HalfmoveClock).IsEqualTo(halfmoveClock);
        await Assert.That(builder.FullmoveNumber).IsEqualTo(fullmoveNumber);
    }

    [Test]
    [Arguments("+3 1", "halfmove clock")]
    [Arguments("-5 1", "halfmove clock")]
    [Arguments("3 +12", "fullmove number")]
    [Arguments("3 -1", "fullmove number")]
    [Arguments("\u0663 1", "halfmove clock")]
    [Arguments("3 1,000", "fullmove number")]
    public async Task TryParseBuilder_SignedOrNonAsciiClocks_AreRejected(string clocks, string field)
    {
        var fen = $"{Board} b KQkq - {clocks}";

        var parsed = Fen.TryParseBuilder(fen, out var builder);
        var exception = Assert.Throws<FormatException>(() => Fen.ParseBuilder(fen));

        await Assert.That(parsed).IsFalse();
        await Assert.That(builder).IsNull();
        await Assert.That(exception.Message).Contains(field);
    }

    [Test]
    [Arguments(Board + "\tb\tKQkq\t-\t0\t1")]
    [Arguments(Board + "\r\nb\r\nKQkq\r\n-\r\n0\r\n1")]
    [Arguments(Board + "   b  KQkq \t -  0   1")]
    [Arguments(" \t" + StartAfterE4 + "\n")]
    public async Task Parse_FieldsSeparatedByAnyWhitespace_AreAccepted(string fen)
    {
        var position = Fen.Parse(fen);
        var record = Epd.Parse(fen);

        await Assert.That(Fen.Format(position)).IsEqualTo(StartAfterE4);
        await Assert.That(Fen.Format(record.Position)).IsEqualTo(StartAfterE4);
    }

    [Test]
    [Arguments(Board + ",b,KQkq,-,0,1")]
    [Arguments(Board + "\u200Bb\u200BKQkq\u200B-\u200B0\u200B1")]
    [Arguments(Board + " b KQkq - 0\u200B1")]
    public async Task TryParse_FieldsSeparatedByNonWhitespace_AreRejected(string fen)
    {
        await Assert.That(Fen.TryParse(fen, out _)).IsFalse();
        await Assert.That(Epd.TryParse(fen, out _)).IsFalse();
    }

    [Test]
    public async Task EpdParse_UnsignedHalfmoveClockOperand_IsAccepted()
    {
        var record = Epd.Parse($"{Board} b KQkq - hmvc 3; fmvn 12;");

        await Assert.That(record.Position.HalfmoveClock).IsEqualTo(3);
        await Assert.That(record.Position.FullmoveNumber).IsEqualTo(12);
    }

    [Test]
    [Arguments("hmvc +3;")]
    [Arguments("fmvn +12;")]
    public async Task EpdTryParse_SignedClockOperand_IsRejected(string operations)
    {
        await Assert.That(Epd.TryParse($"{Board} b KQkq - {operations}", out _)).IsFalse();
    }
}
