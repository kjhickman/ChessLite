namespace ChessLite.Uci.Tests;

public class UciCommandTests
{
    [Test]
    public async Task TryParse_CommandWithoutFields_ReadsEach()
    {
        using (Assert.Multiple())
        {
            await Assert.That(Read("uci")).IsEqualTo(new UciCommand.Uci());
            await Assert.That(Read("isready\r\n")).IsEqualTo(new UciCommand.IsReady());
            await Assert.That(Read("ucinewgame")).IsEqualTo(new UciCommand.NewGame());
            await Assert.That(Read("stop")).IsEqualTo(new UciCommand.Stop());
            await Assert.That(Read("ponderhit")).IsEqualTo(new UciCommand.PonderHit());
            await Assert.That(Read("QUIT")).IsEqualTo(new UciCommand.Quit());
        }
    }

    [Test]
    [Arguments("joho isready")]
    [Arguments("\t joho  a-word-longer-than-any-command isready ")]
    public async Task TryParse_UnknownWordsBeforeTheCommand_AreSkipped(string line)
    {
        await Assert.That(Read(line)).IsEqualTo(new UciCommand.IsReady());
    }

    [Test]
    [Arguments("")]
    [Arguments("  \t")]
    [Arguments("joho")]
    [Arguments("bench 12")]
    [Arguments("debug on")]
    [Arguments("register name stop code quit")]
    [Arguments("setoption")]
    [Arguments("setoption Hash value 64")]
    [Arguments("setoption name")]
    [Arguments("setoption name value 64")]
    [Arguments("position")]
    [Arguments("position fen")]
    [Arguments("position moves e2e4")]
    public async Task TryParse_LineWithNoCommand_ReturnsFalse(string line)
    {
        var isCommand = UciCommand.TryParse(line, out var command);

        await Assert.That(isCommand).IsFalse();
        await Assert.That(command).IsNull();
    }

    [Test]
    [Arguments("setoption name Hash value 64", "Hash", "64")]
    [Arguments("SETOPTION NAME Move  Overhead VALUE 30", "Move Overhead", "30")]
    [Arguments("setoption name Clear Hash", "Clear Hash", null)]
    [Arguments("setoption name EvalFile value nets/my  net.nnue ", "EvalFile", "nets/my  net.nnue")]
    [Arguments("setoption name EvalFile value <empty>", "EvalFile", "")]
    [Arguments("setoption name EvalFile value", "EvalFile", "")]
    [Arguments("setoption name Title value name value 3", "Title", "name value 3")]
    public async Task TryParse_SetOption_ReadsTheNameAndTheValue(string line, string name, string? value)
    {
        await Assert.That(Read(line)).IsEqualTo(new UciCommand.SetOption(name, value));
    }

    [Test]
    public async Task ToString_CommandWithoutFields_WritesItsName()
    {
        using (Assert.Multiple())
        {
            await Assert.That(new UciCommand.Uci().ToString()).IsEqualTo("uci");
            await Assert.That(new UciCommand.IsReady().ToString()).IsEqualTo("isready");
            await Assert.That(new UciCommand.NewGame().ToString()).IsEqualTo("ucinewgame");
            await Assert.That(new UciCommand.Stop().ToString()).IsEqualTo("stop");
            await Assert.That(new UciCommand.PonderHit().ToString()).IsEqualTo("ponderhit");
            await Assert.That(new UciCommand.Quit().ToString()).IsEqualTo("quit");
        }
    }

    [Test]
    [Arguments("Hash", "64", "setoption name Hash value 64")]
    [Arguments("Book", "", "setoption name Book value <empty>")]
    [Arguments("Clear Hash", null, "setoption name Clear Hash")]
    public async Task ToString_SetOption_WritesTheNameAndTheValue(string name, string? value, string line)
    {
        await Assert.That(new UciCommand.SetOption(name, value).ToString()).IsEqualTo(line);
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
            await Assert.That(new UciCommand.SetOption("Book", $"a{lineBreak}quit").ToString()).IsEqualTo("setoption name Book value a quit");
            await Assert.That(new UciCommand.SetOption($"Book{lineBreak}quit", "a").ToString()).IsEqualTo("setoption name Book quit value a");
            await Assert.That(new UciCommand.Go { SearchMoves = [$"e2e4{lineBreak}quit"] }.ToString()).IsEqualTo("go searchmoves e2e4 quit");
            await Assert.That(Read($"position startpos moves e2e4{lineBreak}quit")?.ToString()).IsEqualTo("position startpos moves e2e4 quit");
        }
    }

    private static UciCommand? Read(string line) => UciCommand.TryParse(line, out var command) ? command : null;
}
