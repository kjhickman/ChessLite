using TUnit.Assertions.Enums;

namespace ChessLite.Uci.Tests;

public class UciOptionTests
{
    private static readonly UciOption.Spin Hash = new("Hash", 16, 1, 1024);
    private static readonly UciOption.Check Ponder = new("Ponder", false);
    private static readonly UciOption.Combo Style = new("Style", "Normal", ["Solid", "Normal", "Risky"]);
    private static readonly UciOption.Text Book = new("Book", "");
    private static readonly UciOption.Button ClearHash = new("Clear Hash");

    [Test]
    public async Task TryParse_EachKind_ReadsTheDeclaration()
    {
        using (Assert.Multiple())
        {
            await Assert.That(Read("option name Hash type spin default 16 min 1 max 33554432")).IsEqualTo(new UciOption.Spin("Hash", 16, 1, 33554432));
            await Assert.That(Read("  option name Tune_X type spin default -12 min -64 max 0\r")).IsEqualTo(new UciOption.Spin("Tune_X", -12, -64, 0));
            await Assert.That(Read("option name Syzygy50MoveRule type check default true")).IsEqualTo(new UciOption.Check("Syzygy50MoveRule", true));
            await Assert.That(Read("option name Clear   Hash type button")).IsEqualTo(new UciOption.Button("Clear Hash"));
            await Assert.That(Read("option name Debug Log File type string default <empty>")).IsEqualTo(new UciOption.Text("Debug Log File", ""));
            await Assert.That(Read("option name Debug Log File type string")).IsEqualTo(new UciOption.Text("Debug Log File", ""));
            await Assert.That(Read("option name EvalFile type string default my  nets/a var b.nnue"))
                .IsEqualTo(new UciOption.Text("EvalFile", "my  nets/a var b.nnue"));
        }
    }

    [Test]
    public async Task TryParse_Combo_ReadsTheDefaultAndTheChoicesInOrder()
    {
        var combo = (UciOption.Combo)Read("option name Play Style type combo default Very Solid var Very Solid var Normal var Risky")!;

        await Assert.That(combo.Name).IsEqualTo("Play Style");
        await Assert.That(combo.Default).IsEqualTo("Very Solid");
        await Assert.That(combo.Choices).IsEquivalentTo(["Very Solid", "Normal", "Risky"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task TryParse_ComboChoicesNamedLikeLimits_AreChoices()
    {
        var combo = (UciOption.Combo)Read("option name Depth Mode type combo default avg var min var avg var max depth")!;

        await Assert.That(combo.Default).IsEqualTo("avg");
        await Assert.That(combo.Choices).IsEquivalentTo(["min", "avg", "max depth"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task TryParse_ComboChoiceWithNoText_IsSkipped()
    {
        var combo = (UciOption.Combo)Read("option name Style type combo default Solid var var Solid var")!;

        await Assert.That(combo.Choices).IsEquivalentTo(["Solid"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("option name Hash type spin default 16 default lots min 1 max 1024")]
    [Arguments("option name Hash type spin default 16 min 1 max 1024 default 99999999999999999999")]
    [Arguments("option name Hash type spin default 16 min 1 min low max 1024 max")]
    public async Task TryParse_SpinNumberRepeatedUnreadably_KeepsTheEarlierNumber(string line)
    {
        await Assert.That(Read(line)).IsEqualTo(new UciOption.Spin("Hash", 16, 1, 1024));
    }

    [Test]
    public async Task TryParse_CheckDefaultRepeatedUnreadably_KeepsTheEarlierDefault()
    {
        await Assert.That(Read("option name Ponder type check default true default maybe")).IsEqualTo(new UciOption.Check("Ponder", true));
    }

    [Test]
    public async Task TryParse_WordsAfterACheckOrSpinDefault_AreSkipped()
    {
        using (Assert.Multiple())
        {
            await Assert.That(Read("option name Ponder type check default true extra")).IsEqualTo(new UciOption.Check("Ponder", true));
            await Assert.That(Read("option name Hash type spin default 16 MB min 1 max 1024")).IsEqualTo(new UciOption.Spin("Hash", 16, 1, 1024));
        }
    }

    [Test]
    [Arguments("option name Hash type spin default 2048 min 1 max 1024")]
    [Arguments("option name Hash type spin default 5 min 9 max 3")]
    [Arguments("option name Style type combo default Wild var Solid var Normal")]
    public async Task TryParse_DefaultTheOptionDoesNotTake_IsKept(string line)
    {
        await Assert.That(Read(line)?.ToString()).IsEqualTo(line);
    }

    [Test]
    [Arguments("option")]
    [Arguments("option name Hash")]
    [Arguments("option name type button")]
    [Arguments("option Hash type button")]
    [Arguments("option name Hash type dial default 16")]
    [Arguments("option name Hash type spin default sixteen min 1 max 33554432")]
    [Arguments("option name Hash type spin default 16 max 33554432")]
    [Arguments("option name Hash type spin default 16 min 1")]
    [Arguments("option name Seed type spin default 0 min 0 max 18446744073709551615")]
    [Arguments("option name Ponder type check default maybe")]
    [Arguments("option name Ponder type check")]
    [Arguments("option name Style type combo var Solid")]
    [Arguments("option name Style type combo default Solid")]
    [Arguments("option name Style type combo default Solid var")]
    public async Task TryParse_DeclarationThatLacksSomething_ReturnsFalse(string line)
    {
        await Assert.That(UciMessage.TryParse(line, out _)).IsFalse();
    }

    [Test]
    public async Task ToString_EachKind_WritesTheDeclaration()
    {
        using (Assert.Multiple())
        {
            await Assert.That(new UciOption.Spin("Move Overhead", 10, 0, 5000).ToString()).IsEqualTo("option name Move Overhead type spin default 10 min 0 max 5000");
            await Assert.That(new UciOption.Check("Ponder", false).ToString()).IsEqualTo("option name Ponder type check default false");
            await Assert.That(new UciOption.Check("Syzygy50MoveRule", true).ToString()).IsEqualTo("option name Syzygy50MoveRule type check default true");
            await Assert.That(Style.ToString()).IsEqualTo("option name Style type combo default Normal var Solid var Normal var Risky");
            await Assert.That(new UciOption.Text("EvalFile", "").ToString()).IsEqualTo("option name EvalFile type string default <empty>");
            await Assert.That(new UciOption.Text("EvalFile", "a.nnue").ToString()).IsEqualTo("option name EvalFile type string default a.nnue");
            await Assert.That(new UciOption.Button("Clear Hash").ToString()).IsEqualTo("option name Clear Hash type button");
        }
    }

    [Test]
    public async Task DefaultText_EachKind_IsWhatSetOptionWouldSend()
    {
        using (Assert.Multiple())
        {
            await Assert.That(Hash.DefaultText).IsEqualTo("16");
            await Assert.That(Ponder.DefaultText).IsEqualTo("false");
            await Assert.That(Style.DefaultText).IsEqualTo("Normal");
            await Assert.That(Book.DefaultText).IsEqualTo("");
            await Assert.That(ClearHash.DefaultText).IsNull();
        }
    }

    [Test]
    [Arguments("clear hash", true)]
    [Arguments("CLEAR HASH", true)]
    [Arguments("Hash", false)]
    public async Task Matches_Name_ComparesInAnyCase(string name, bool matches)
    {
        await Assert.That(ClearHash.Matches(name)).IsEqualTo(matches);
    }

    [Test]
    public async Task TryAccept_ValueTheOptionTakes_ReturnsItAsUciSetsIt()
    {
        using (Assert.Multiple())
        {
            await Assert.That(Accepted(Hash, "0064")).IsEqualTo("64");
            await Assert.That(Accepted(Hash, "+64")).IsEqualTo("64");
            await Assert.That(Accepted(Hash, "1024")).IsEqualTo("1024");
            await Assert.That(Accepted(Ponder, "True")).IsEqualTo("true");
            await Assert.That(Accepted(Ponder, "FALSE")).IsEqualTo("false");
            await Assert.That(Accepted(Style, "risky")).IsEqualTo("Risky");
            await Assert.That(Accepted(Book, "books/main book.bin")).IsEqualTo("books/main book.bin");
            await Assert.That(Accepted(Book, "")).IsEqualTo("");
        }
    }

    [Test]
    public async Task TryAccept_ValueTheOptionDoesNotTake_ReturnsFalse()
    {
        using (Assert.Multiple())
        {
            await Assert.That(Accepted(Hash, "0")).IsNull();
            await Assert.That(Accepted(Hash, "1025")).IsNull();
            await Assert.That(Accepted(Hash, "lots")).IsNull();
            await Assert.That(Accepted(Hash, "99999999999999999999")).IsNull();
            await Assert.That(Accepted(Ponder, "1")).IsNull();
            await Assert.That(Accepted(Style, "Wild")).IsNull();
            await Assert.That(Accepted(ClearHash, "true")).IsNull();
        }
    }

    [Test]
    [Arguments("\n")]
    [Arguments("\r")]
    [Arguments("\r\n")]
    [Arguments("\u2028")]
    public async Task TryAccept_TextWithALineBreak_ReturnsFalse(string lineBreak)
    {
        var broken = new UciOption.Combo("Style", "Solid", ["Solid", $"Very{lineBreak}Risky"]);

        using (Assert.Multiple())
        {
            await Assert.That(Accepted(Book, $"64{lineBreak}quit")).IsNull();
            await Assert.That(Accepted(Book, $"64{lineBreak}")).IsNull();
            await Assert.That(Accepted(Hash, $"64{lineBreak}")).IsNull();
            await Assert.That(Accepted(Ponder, $"true{lineBreak}")).IsNull();
            await Assert.That(Accepted(broken, $"Very{lineBreak}Risky")).IsNull();
        }
    }

    [Test]
    public async Task TryAccept_Null_Throws()
    {
        await Assert.That(() => Book.TryAccept(null!, out _)).Throws<ArgumentNullException>();
    }

    [Test]
    [Arguments(0L, 1L)]
    [Arguments(3L, 3L)]
    [Arguments(99L, 4L)]
    public async Task Clamp_Number_MovesItInsideTheLimits(long value, long expected)
    {
        await Assert.That(new UciOption.Spin("Test", 1, 1, 4).Clamp(value)).IsEqualTo(expected);
    }

    [Test]
    public async Task Clamp_LimitsTheWrongWayRound_ReturnsMin()
    {
        await Assert.That(new UciOption.Spin("Test", 1, 9, 3).Clamp(5)).IsEqualTo(9);
    }

    private static UciMessage? Read(string line) => UciMessage.TryParse(line, out var message) ? message : null;

    private static string? Accepted(UciOption option, string text) => option.TryAccept(text, out var value) ? value : null;
}
