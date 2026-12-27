using TUnit.Assertions.Enums;

namespace ChessLite.Uci.Tests;

public class UciInfoTests
{
    [Test]
    public async Task TryParse_EveryField_ReadsEachIntoItsProperty()
    {
        var info = Read("info depth 12 seldepth 20 multipv 2 score cp -18 nodes 585 nps 292500 time 1500 hashfull 42 tbhits 7 currmove e2e4 currmovenumber 3 pv c7c5 g1f3 b8c6 string two  words");

        using (Assert.Multiple())
        {
            await Assert.That(info.Depth).IsEqualTo(12);
            await Assert.That(info.SelectiveDepth).IsEqualTo(20);
            await Assert.That(info.MultiPv).IsEqualTo(2);
            await Assert.That(info.Score).IsEqualTo(UciScore.Centipawns(-18));
            await Assert.That(info.Nodes).IsEqualTo(585);
            await Assert.That(info.NodesPerSecond).IsEqualTo(292500);
            await Assert.That(info.Time).IsEqualTo(TimeSpan.FromSeconds(1.5));
            await Assert.That(info.HashFull).IsEqualTo(42);
            await Assert.That(info.TablebaseHits).IsEqualTo(7);
            await Assert.That(info.CurrentMove).IsEqualTo("e2e4");
            await Assert.That(info.CurrentMoveNumber).IsEqualTo(3);
            await Assert.That(info.Pv).IsEquivalentTo(["c7c5", "g1f3", "b8c6"], CollectionOrdering.Matching);
            await Assert.That(info.Text).IsEqualTo("two  words");
        }
    }

    [Test]
    public async Task ToString_EveryField_WritesThemInTheDocumentedOrder()
    {
        var info = new UciMessage.Info
        {
            Text = "two  words",
            Pv = ["c7c5", "g1f3", "b8c6"],
            CurrentMoveNumber = 3,
            CurrentMove = "e2e4",
            TablebaseHits = 7,
            HashFull = 42,
            Time = TimeSpan.FromSeconds(1.5),
            NodesPerSecond = 292500,
            Nodes = 585,
            Score = UciScore.Centipawns(-18),
            MultiPv = 2,
            SelectiveDepth = 20,
            Depth = 12,
        };

        await Assert.That(info.ToString()).IsEqualTo("info depth 12 seldepth 20 multipv 2 score cp -18 nodes 585 nps 292500 time 1500 hashfull 42 tbhits 7 currmove e2e4 currmovenumber 3 pv c7c5 g1f3 b8c6 string two  words");
    }

    [Test]
    [Arguments("info")]
    [Arguments("info strength 5")]
    public async Task TryParse_InfoWithNoKnownField_ReadsAnInfoWithNothingSet(string line)
    {
        await Assert.That(Read(line)).IsEqualTo(new UciMessage.Info());
    }

    [Test]
    public async Task TryParse_FieldsAfterThePv_AreRead()
    {
        var info = Read("info pv e2e4 e7e5 score cp 5 depth 3");

        await Assert.That(info.Pv).IsEquivalentTo(["e2e4", "e7e5"], CollectionOrdering.Matching);
        await Assert.That(info.Score).IsEqualTo(UciScore.Centipawns(5));
        await Assert.That(info.Depth).IsEqualTo(3);
    }

    [Test]
    [Arguments("wdl 500 400 100")]
    [Arguments("currline 1 d2d4 d7d5")]
    [Arguments("refutation d2d4 d7d5")]
    [Arguments("cpuload 900")]
    [Arguments("sbhits 4")]
    public async Task TryParse_FieldWithNoProperty_IsSkippedAndEndsThePv(string field)
    {
        var info = Read($"info depth 3 pv e2e4 e7e5 {field} nodes 7");

        await Assert.That(info.ToString()).IsEqualTo("info depth 3 nodes 7 pv e2e4 e7e5");
    }

    [Test]
    [Arguments("info string NNUE evaluation using nn-1a298aa575a0.nnue (109MiB, (86896, 1024, 32, 32, 1))", "NNUE evaluation using nn-1a298aa575a0.nnue (109MiB, (86896, 1024, 32, 32, 1))")]
    [Arguments("info string depth 5 multipv x", "depth 5 multipv x")]
    [Arguments("info string", "")]
    public async Task TryParse_String_TakesTheRestOfTheLineAsText(string line, string text)
    {
        var info = Read(line);

        await Assert.That(info).IsEqualTo(new UciMessage.Info { Text = text });
    }

    [Test]
    [Arguments("info score mate -3 upperbound", -3, true, UciBound.Upper)]
    [Arguments("info score cp 31 lowerbound", 31, false, UciBound.Lower)]
    [Arguments("info score lowerbound cp 31", 31, false, UciBound.Lower)]
    [Arguments("info score mate 2", 2, true, UciBound.Exact)]
    [Arguments("info score mate 2 cp 9000", 2, true, UciBound.Exact)]
    public async Task TryParse_Score_ReadsItsKindAndBound(string line, int value, bool isMate, UciBound bound)
    {
        await Assert.That(Read(line).Score).IsEqualTo(isMate ? UciScore.MateIn(value, bound) : UciScore.Centipawns(value, bound));
    }

    [Test]
    [Arguments("info depth 1 score cp 0 time 1000000000000000 pv e2e4", "info depth 1 score cp 0 pv e2e4")]
    [Arguments("info time -1000000000000000 depth 1", "info depth 1")]
    [Arguments("info depth 4294967297 score cp 4294967396 pv e2e4", "info pv e2e4")]
    [Arguments("info score mate 4294967298 hashfull 4294967298 nodes 5", "info nodes 5")]
    [Arguments("info score cp -2147483648 nodes 5", "info nodes 5")]
    [Arguments("info score mate -2147483648 nodes 5", "info nodes 5")]
    [Arguments("info nodes 99999999999999999999 nps -99999999999999999999 depth 1", "info depth 1")]
    [Arguments("info depth x nodes 5", "info nodes 5")]
    [Arguments("info depth 3.5 nodes 5", "info nodes 5")]
    [Arguments("info depth 4 depth x depth 4294967297", "info depth 4")]
    [Arguments("info depth 4 depth 5", "info depth 5")]
    public async Task TryParse_NumberThatDoesNotFit_IsNotReadAndTheRestIs(string line, string read)
    {
        await Assert.That(Read(line).ToString()).IsEqualTo(read);
    }

    [Test]
    public async Task TryParse_NumbersAtTheirLimits_AreRead()
    {
        const string Line = "info depth 2147483647 score cp -2147483647 nodes 9223372036854775807 time 922337203685477";

        var info = Read(Line);

        await Assert.That(info.Time).IsEqualTo(TimeSpan.FromTicks(9_223_372_036_854_770_000));
        await Assert.That(info.ToString()).IsEqualTo(Line);
    }

    [Test]
    [Arguments("info depth 1 score cp nodes 5 pv e2e4", "info depth 1 nodes 5 pv e2e4")]
    [Arguments("info depth seldepth 5", "info seldepth 5")]
    [Arguments("info currmove currmovenumber 5", "info currmovenumber 5")]
    [Arguments("info time pv e2e4", "info pv e2e4")]
    public async Task TryParse_FieldWithNoValue_DoesNotTakeTheNextFieldName(string line, string read)
    {
        await Assert.That(Read(line).ToString()).IsEqualTo(read);
    }

    [Test]
    [Arguments("info depth 1 multipv x score cp 5 pv e2e4")]
    [Arguments("info depth 1 multipv 4294967297 score cp 5 pv e2e4")]
    [Arguments("info depth 1 multipv score cp 5 pv e2e4")]
    [Arguments("info depth 1 score cp 5 pv e2e4 multipv")]
    public async Task TryParse_MultiPvWithNoReadableValue_ReturnsFalse(string line)
    {
        var isMessage = UciMessage.TryParse(line, out var message);

        await Assert.That(isMessage).IsFalse();
        await Assert.That(message).IsNull();
    }

    [Test]
    [Arguments("info depth 20 multipv 2 pv d7d5", 2)]
    [Arguments("info depth 20 multipv 0 pv d7d5", 0)]
    [Arguments("info depth 20 pv d7d5", null)]
    public async Task TryParse_MultiPv_ReadsTheRankAsSent(string line, int? rank)
    {
        await Assert.That(Read(line).MultiPv).IsEqualTo(rank);
    }

    [Test]
    [Arguments(0, 0, 0, 0L, 0L, 0, 0, 0L, "", "info depth 0 seldepth 0 multipv 1 score cp 0 nodes 0 nps 0 time 0 hashfull 0 tbhits 0")]
    [Arguments(2, 3, 34, 100L, 10000L, 10, 0, 7L, "", "info depth 2 seldepth 3 multipv 1 score cp 34 nodes 100 nps 10000 time 10 hashfull 0 tbhits 7")]
    [Arguments(5, 7, -12, 2000L, 500000L, 4, 3, 0L, "d2d4 d7d5", "info depth 5 seldepth 7 multipv 1 score cp -12 nodes 2000 nps 500000 time 4 hashfull 3 tbhits 0 pv d2d4 d7d5")]
    public async Task ToString_SearchLine_WritesTheLineVeloceWrites(
        int depth, int selectiveDepth, int centipawns, long nodes, long nodesPerSecond, int milliseconds, int hashFull, long tablebaseHits, string pv, string line)
    {
        var info = new UciMessage.Info
        {
            Depth = depth,
            SelectiveDepth = selectiveDepth,
            MultiPv = 1,
            Score = UciScore.Centipawns(centipawns),
            Nodes = nodes,
            NodesPerSecond = nodesPerSecond,
            Time = TimeSpan.FromMilliseconds(milliseconds),
            HashFull = hashFull,
            TablebaseHits = tablebaseHits,
            Pv = pv.Split(' ', StringSplitOptions.RemoveEmptyEntries),
        };

        await Assert.That(info.ToString()).IsEqualTo(line);
    }

    [Test]
    public async Task ToString_Score_WritesItsKindAndBound()
    {
        using (Assert.Multiple())
        {
            await Assert.That(Write(UciScore.MateIn(2))).IsEqualTo("info score mate 2");
            await Assert.That(Write(UciScore.MateIn(-2, UciBound.Upper))).IsEqualTo("info score mate -2 upperbound");
            await Assert.That(Write(UciScore.MateIn(3, UciBound.Lower))).IsEqualTo("info score mate 3 lowerbound");
            await Assert.That(Write(UciScore.Centipawns(382, UciBound.Lower))).IsEqualTo("info score cp 382 lowerbound");
            await Assert.That(Write(UciScore.Centipawns(-57, UciBound.Upper))).IsEqualTo("info score cp -57 upperbound");
        }

        static string Write(UciScore score) => new UciMessage.Info { Score = score }.ToString();
    }

    [Test]
    public async Task ToString_PartOfTheFields_WritesOnlyThose()
    {
        using (Assert.Multiple())
        {
            await Assert.That(new UciMessage.Info { Depth = 12, CurrentMove = "a7a8q", CurrentMoveNumber = 3 }.ToString())
                .IsEqualTo("info depth 12 currmove a7a8q currmovenumber 3");
            await Assert.That(new UciMessage.Info { Nodes = 1_500_000, NodesPerSecond = 1_000_000, Time = TimeSpan.FromSeconds(1.5), HashFull = 42, TablebaseHits = 0 }.ToString())
                .IsEqualTo("info nodes 1500000 nps 1000000 time 1500 hashfull 42 tbhits 0");
            await Assert.That(new UciMessage.Info { Text = "illegal move: e2e4" }.ToString()).IsEqualTo("info string illegal move: e2e4");
        }
    }

    [Test]
    [Arguments(1.9, "info time 1")]
    [Arguments(0.4, "info time 0")]
    [Arguments(-1.9, "info time -1")]
    public async Task ToString_TimeWithAFractionOfAMillisecond_DropsTheFraction(double milliseconds, string line)
    {
        await Assert.That(new UciMessage.Info { Time = TimeSpan.FromMilliseconds(milliseconds) }.ToString()).IsEqualTo(line);
    }

    private static UciMessage.Info Read(string line) =>
        UciMessage.TryParse(line, out var message) && message is UciMessage.Info info
            ? info
            : throw new InvalidOperationException($"'{line}' holds no info message.");
}
