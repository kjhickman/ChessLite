using TUnit.Assertions.Enums;

namespace ChessLite.Uci.Tests;

public class UciGoTests
{
    private const string EveryField = "go ponder infinite perft 1 wtime 2 btime -3 winc 4 binc 5 movestogo 6 movetime 7 depth 8 nodes 9 mate 10 searchmoves e2e4 d2d4";

    [Test]
    public async Task TryParse_EveryField_ReadsEachIntoItsProperty()
    {
        var go = Read(EveryField);

        using (Assert.Multiple())
        {
            await Assert.That(go.Ponder).IsTrue();
            await Assert.That(go.Infinite).IsTrue();
            await Assert.That(go.Perft).IsEqualTo(1);
            await Assert.That(go.WhiteTimeMilliseconds).IsEqualTo(2);
            await Assert.That(go.BlackTimeMilliseconds).IsEqualTo(-3);
            await Assert.That(go.WhiteIncrementMilliseconds).IsEqualTo(4);
            await Assert.That(go.BlackIncrementMilliseconds).IsEqualTo(5);
            await Assert.That(go.MovesToGo).IsEqualTo(6);
            await Assert.That(go.MoveTimeMilliseconds).IsEqualTo(7);
            await Assert.That(go.Depth).IsEqualTo(8);
            await Assert.That(go.Nodes).IsEqualTo(9);
            await Assert.That(go.Mate).IsEqualTo(10);
            await Assert.That(go.SearchMoves).IsEquivalentTo(["e2e4", "d2d4"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task ToString_EveryField_WritesThemInTheDocumentedOrder()
    {
        var go = new UciCommand.Go
        {
            SearchMoves = ["e2e4", "d2d4"],
            Mate = 10,
            Nodes = 9,
            Depth = 8,
            MoveTimeMilliseconds = 7,
            MovesToGo = 6,
            BlackIncrementMilliseconds = 5,
            WhiteIncrementMilliseconds = 4,
            BlackTimeMilliseconds = -3,
            WhiteTimeMilliseconds = 2,
            Perft = 1,
            Infinite = true,
            Ponder = true,
        };

        await Assert.That(go.ToString()).IsEqualTo(EveryField);
    }

    [Test]
    public async Task ToString_PartOfTheFields_WritesOnlyThose()
    {
        using (Assert.Multiple())
        {
            await Assert.That(new UciCommand.Go().ToString()).IsEqualTo("go");
            await Assert.That(new UciCommand.Go { Infinite = true }.ToString()).IsEqualTo("go infinite");
            await Assert.That(new UciCommand.Go { Perft = 5 }.ToString()).IsEqualTo("go perft 5");
            await Assert.That(new UciCommand.Go { MoveTimeMilliseconds = 1000, Depth = 8, Nodes = 100_000 }.ToString())
                .IsEqualTo("go movetime 1000 depth 8 nodes 100000");
            await Assert.That(new UciCommand.Go { WhiteTimeMilliseconds = 58_000, BlackTimeMilliseconds = 60_000, WhiteIncrementMilliseconds = 2_000, BlackIncrementMilliseconds = 1_000 }.ToString())
                .IsEqualTo("go wtime 58000 btime 60000 winc 2000 binc 1000");
            await Assert.That(new UciCommand.Go { Ponder = true, WhiteTimeMilliseconds = 57_000, BlackTimeMilliseconds = 61_000, MovesToGo = 3 }.ToString())
                .IsEqualTo("go ponder wtime 57000 btime 61000 movestogo 3");
        }
    }

    [Test]
    [Arguments("go", "go")]
    [Arguments("GO DEPTH 7", "go depth 7")]
    [Arguments("joho go depth 7", "go depth 7")]
    [Arguments("go nodes 400 infinite", "go infinite nodes 400")]
    [Arguments("go wtime 60000 btime 60000 ponder", "go ponder wtime 60000 btime 60000")]
    [Arguments("go wtime 8000 movestogo 4 movetime 1900", "go wtime 8000 movestogo 4 movetime 1900")]
    [Arguments("go wtime 0 btime 60000", "go wtime 0 btime 60000")]
    [Arguments("go quickly depth 5 please", "go depth 5")]
    [Arguments("go depth 4 depth 6", "go depth 6")]
    [Arguments("go perft 5", "go perft 5")]
    [Arguments("go perft invalid depth 2", "go depth 2")]
    public async Task TryParse_FieldsInAnyOrder_ReadsWhatUciDefines(string line, string read)
    {
        await Assert.That(Read(line).ToString()).IsEqualTo(read);
    }

    [Test]
    [Arguments("go depth abc", "go")]
    [Arguments("go depth", "go")]
    [Arguments("go depth 4 depth x", "go depth 4")]
    [Arguments("go depth 4294967297 nodes 5", "go nodes 5")]
    [Arguments("go movestogo 4294967297 mate 4294967297 perft 4294967297 nodes 5", "go nodes 5")]
    [Arguments("go wtime 9223372036854775808 btime 5", "go btime 5")]
    [Arguments("go depth nodes 5", "go nodes 5")]
    [Arguments("go movetime infinite", "go infinite")]
    public async Task TryParse_ValueThatCannotBeRead_IsSkippedAndTheRestIsRead(string line, string read)
    {
        await Assert.That(Read(line).ToString()).IsEqualTo(read);
    }

    [Test]
    [Arguments("go depth 0")]
    [Arguments("go mate -2")]
    [Arguments("go perft -2")]
    [Arguments("go movestogo 0 movetime -5 nodes 0")]
    [Arguments("go wtime 9223372036854775807 winc 9223372036854775807 movestogo 1")]
    [Arguments("go movetime 9223372036854775807")]
    public async Task TryParse_NumberThatFits_IsKeptAsSent(string line)
    {
        await Assert.That(Read(line).ToString()).IsEqualTo(line);
    }

    [Test]
    [Arguments("go depth 4 searchmoves h2h3", "h2h3", 4)]
    [Arguments("go searchmoves h2h3 a2a3 depth 4", "h2h3 a2a3", 4)]
    [Arguments("go searchmoves H2H3 b7b8Q INFINITE", "h2h3 b7b8q", null)]
    [Arguments("go searchmoves e2e5 garbage h2h3 wtime 1000", "e2e5 garbage h2h3", null)]
    [Arguments("go searchmoves h2h3 depth x a2a3", "h2h3", null)]
    [Arguments("go searchmoves h2h3 depth 4 searchmoves a2a3", "h2h3 a2a3", 4)]
    [Arguments("go depth 4 searchmoves", "", 4)]
    [Arguments("go depth 4 searchmoves MATE h2h3", "", 4)]
    public async Task TryParse_SearchMoves_TakesWordsInLowerCaseUpToTheNextField(string line, string moves, int? depth)
    {
        var go = Read(line);

        await Assert.That(string.Join(' ', go.SearchMoves)).IsEqualTo(moves);
        await Assert.That(go.Depth).IsEqualTo(depth);
    }

    [Test]
    public async Task Equals_SameFieldsAndNoSearchMoves_ReturnsTrue()
    {
        await Assert.That(Read("go depth 5 wtime 1000")).IsEqualTo(Read("go wtime 1000 depth 5"));
    }

    private static UciCommand.Go Read(string line) =>
        UciCommand.TryParse(line, out var command) && command is UciCommand.Go go
            ? go
            : throw new InvalidOperationException($"'{line}' holds no go command.");
}
