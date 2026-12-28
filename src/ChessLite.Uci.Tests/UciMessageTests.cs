namespace ChessLite.Uci.Tests;

public class UciMessageTests
{
    [Test]
    [Arguments("id name Stockfish 19", "Stockfish 19")]
    [Arguments("  id\tname  Veloce 1.2.3 \r\n", "Veloce 1.2.3")]
    public async Task TryParse_IdName_ReadsTheName(string line, string name)
    {
        await Assert.That(Read(line)).IsEqualTo(new UciMessage.IdName(name));
    }

    [Test]
    public async Task TryParse_IdAuthor_ReadsTheAuthor()
    {
        await Assert.That(Read("id author the Stockfish developers (see AUTHORS file)"))
            .IsEqualTo(new UciMessage.IdAuthor("the Stockfish developers (see AUTHORS file)"));
    }

    [Test]
    public async Task TryParse_UciOkAndReadyOk_ReadsEach()
    {
        await Assert.That(Read("uciok")).IsEqualTo(new UciMessage.UciOk());
        await Assert.That(Read("readyok\r")).IsEqualTo(new UciMessage.ReadyOk());
    }

    [Test]
    [Arguments("bestmove e7e5 ponder g1f3", "e7e5", "g1f3")]
    [Arguments("bestmove e7e5", "e7e5", null)]
    [Arguments("bestmove (none)", "(none)", null)]
    [Arguments("bestmove 0000", "0000", null)]
    [Arguments("bestmove e7e5 ponder", "e7e5", null)]
    [Arguments("bestmove e7e5 ponder ponder", "e7e5", null)]
    public async Task TryParse_BestMove_ReadsTheMoveAndThePonderMove(string line, string move, string? ponder)
    {
        await Assert.That(Read(line)).IsEqualTo(new UciMessage.BestMove(move, ponder));
    }

    [Test]
    [Arguments("")]
    [Arguments(" \t ")]
    [Arguments("Stockfish 19 by the Stockfish developers (see AUTHORS file)")]
    [Arguments("No bestmove e2e4 yet")]
    [Arguments("copyprotection ok")]
    [Arguments("registration checking")]
    [Arguments("joho uciok")]
    [Arguments("uciok will follow")]
    [Arguments("readyok not yet")]
    [Arguments("UCIOK")]
    [Arguments("INFO depth 3")]
    [Arguments("id")]
    [Arguments("id name")]
    [Arguments("id author")]
    [Arguments("id version 3")]
    [Arguments("bestmove")]
    [Arguments("bestmove ponder e2e4")]
    public async Task TryParse_LineWithNoMessage_ReturnsFalse(string line)
    {
        var isMessage = UciMessage.TryParse(line, out var message);

        await Assert.That(isMessage).IsFalse();
        await Assert.That(message).IsNull();
    }

    [Test]
    public async Task ToString_EachMessage_WritesItsLine()
    {
        using (Assert.Multiple())
        {
            await Assert.That(new UciMessage.IdName("Veloce 1.2.3").ToString()).IsEqualTo("id name Veloce 1.2.3");
            await Assert.That(new UciMessage.IdAuthor("Kyle Hickman").ToString()).IsEqualTo("id author Kyle Hickman");
            await Assert.That(new UciMessage.UciOk().ToString()).IsEqualTo("uciok");
            await Assert.That(new UciMessage.ReadyOk().ToString()).IsEqualTo("readyok");
            await Assert.That(new UciMessage.BestMove("e2e4", "e7e5").ToString()).IsEqualTo("bestmove e2e4 ponder e7e5");
            await Assert.That(new UciMessage.BestMove("e2e4").ToString()).IsEqualTo("bestmove e2e4");
            await Assert.That(new UciMessage.BestMove("0000").ToString()).IsEqualTo("bestmove 0000");
        }
    }

    [Test]
    [Arguments("\n")]
    [Arguments("\r")]
    [Arguments("\r\n")]
    [Arguments("\u2028")]
    public async Task ToString_LineBreakInAText_WritesASpace(string lineBreak)
    {
        using (Assert.Multiple())
        {
            await Assert.That(new UciMessage.IdName($"Engine{lineBreak}uciok").ToString()).IsEqualTo("id name Engine uciok");
            await Assert.That(new UciMessage.BestMove($"e2e4{lineBreak}uciok").ToString()).IsEqualTo("bestmove e2e4 uciok");
            await Assert.That(new UciMessage.BestMove("e2e4", $"e7e5{lineBreak}uciok").ToString()).IsEqualTo("bestmove e2e4 ponder e7e5 uciok");
            await Assert.That(new UciMessage.Info { Text = $"a{lineBreak}bestmove e2e4" }.ToString()).IsEqualTo("info string a bestmove e2e4");
            await Assert.That(new UciMessage.Info { Pv = ["e2e4", $"e7e5{lineBreak}uciok"] }.ToString()).IsEqualTo("info pv e2e4 e7e5 uciok");
            await Assert.That(new UciOption.Text($"Book{lineBreak}File", $"a{lineBreak}uciok").ToString())
                .IsEqualTo("option name Book File type string default a uciok");
            await Assert.That(new UciOption.Combo("Style", "Solid", ["Solid", $"Risky{lineBreak}uciok"]).ToString())
                .IsEqualTo("option name Style type combo default Solid var Solid var Risky uciok");
        }
    }

    private static UciMessage? Read(string line) => UciMessage.TryParse(line, out var message) ? message : null;
}
