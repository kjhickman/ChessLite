using ChessLite.Parsing;
using TUnit.Assertions.Enums;

namespace ChessLite.Tests;

public class ReadGamesTests
{
    [Test]
    public async Task ReadGames_ThreeGames_YieldsThreeEntriesInFileOrder()
    {
        const string pgn = """
            [Event "First"]
            [White "Ann"]
            [Black "Bob"]
            [Result "1-0"]

            1. e4 e5 2. Nf3 1-0

            [Event "Second"]
            [Result "0-1"]

            1. d4 d5 0-1

            [Event "Third"]
            [Result "1/2-1/2"]

            1. c4 1/2-1/2
            """;

        var entries = Read(pgn);

        await Assert.That(entries.Select(entry => entry.Headers["Event"]))
            .IsEquivalentTo(new[] { "First", "Second", "Third" }, CollectionOrdering.Matching);
        await Assert.That(entries[0].Headers["White"]).IsEqualTo("Ann");
        await Assert.That(entries[0].Headers["Black"]).IsEqualTo("Bob");
        await Assert.That(entries.Select(entry => entry.Parse().Mainline.Count))
            .IsEquivalentTo(new[] { 3, 2, 1 }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task ReadGames_MalformedMiddleGame_FailsThatEntryAndReadsTheRest()
    {
        const string pgn = """
            [Event "First"]

            1. e4 e5 *

            [Event "Broken"]

            1. e4 e5 2. Qz9 *

            [Event "Third"]

            1. d4 *
            """;

        var entries = Read(pgn);
        var brokenParsed = entries[1].TryParse(out var broken);

        await Assert.That(entries.Count).IsEqualTo(3);
        await Assert.That(entries[0].TryParse(out _)).IsTrue();
        await Assert.That(entries[1].Headers["Event"]).IsEqualTo("Broken");
        await Assert.That(brokenParsed).IsFalse();
        await Assert.That(broken).IsNull();
        await Assert.That(entries[2].Headers["Event"]).IsEqualTo("Third");
        await Assert.That(entries[2].Parse().Mainline.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ReadGames_UnclosedBraceCommentInMiddleGame_FailsThatEntryAndReadsTheRest()
    {
        const string pgn = """
            [Event "First"]

            1. e4 e5 1-0

            [Event "Unclosed"]

            1. d4 {this comment never closes d5 2. c4 0-1

            [Event "Third"]

            1. c4 {closed} c5 1/2-1/2

            [Event "Fourth"]

            1. Nf3 *
            """;

        var entries = Read(pgn);

        await Assert.That(entries.Select(entry => entry.Headers["Event"]))
            .IsEquivalentTo(new[] { "First", "Unclosed", "Third", "Fourth" }, CollectionOrdering.Matching);
        await Assert.That(entries.Select(entry => entry.TryParse(out _)))
            .IsEquivalentTo(new[] { true, false, true, true }, CollectionOrdering.Matching);
        await Assert.That(entries[2].Parse().Result).IsEqualTo(PgnResult.Draw);
    }

    [Test]
    public async Task ReadGames_UnclosedBraceComment_EndsGameAtNextTagSection()
    {
        const string pgn = """
            [Event "Unclosed"]

            1. e4 {this comment never closes e5 *
            [a bracket line with no blank line before it]

            [Event "Next"]

            1. d4 *
            """;

        var entries = Read(pgn);
        var exception = Assert.Throws<ArgumentException>(() => entries[0].Parse());

        await Assert.That(entries.Count).IsEqualTo(2);
        await Assert.That(exception).IsNotNull();
        await Assert.That(entries[1].Headers["Event"]).IsEqualTo("Next");
        await Assert.That(entries[1].Parse().Mainline.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ReadGames_UnclosedVariation_EndsGameAtNextTagSection()
    {
        const string pgn = """
            [Event "Unclosed"]

            1. e4 (1. d4 d5 2. c4 e5 *

            [Event "Next"]

            1. d4 *
            """;

        var entries = Read(pgn);
        var exception = Assert.Throws<ArgumentException>(() => entries[0].Parse());

        await Assert.That(entries.Count).IsEqualTo(2);
        await Assert.That(exception).IsNotNull();
        await Assert.That(entries[1].Headers["Event"]).IsEqualTo("Next");
        await Assert.That(entries[1].Parse().Mainline.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ReadGames_CommentCommandLineAfterBlankLineInsideComment_KeepsOneGame()
    {
        const string pgn = "[Event \"G1\"]\n\n1. e4 {note\n\n[%clk 0:03:00]} e5 *";

        var entries = Read(pgn);
        var record = entries[0].Parse();

        await Assert.That(entries.Count).IsEqualTo(1);
        await Assert.That(record.Mainline.Count).IsEqualTo(2);
        await Assert.That(record.Comments[0]).IsEqualTo("note\n\n[%clk 0:03:00]");
    }

    [Test]
    [Arguments("a\n\n[b")]
    [Arguments("a\n\n[b\nc")]
    [Arguments("a\n\n[Event \"x\"]\n% d\n\ne")]
    [Arguments("a\n\n[b\n\n[%clk 0:01:00]")]
    [Arguments("a\n\n[b\n\n[c")]
    public async Task ReadGames_FormattedCommentWithTagLineAfterBlankLine_ReadsOneGame(string comment)
    {
        var game = new Game();
        game.MakeSanMove("e4");
        game.MakeSanMove("e5");
        var record = Pgn.FromGame(game, comments: [comment, null]);

        var entries = Read(Pgn.Format(record));
        var parsed = entries[0].Parse();

        await Assert.That(entries.Count).IsEqualTo(1);
        await Assert.That(parsed.Mainline).IsEquivalentTo(record.Mainline, CollectionOrdering.Matching);
        await Assert.That(parsed.Comments).IsEquivalentTo(record.Comments, CollectionOrdering.Matching);
    }

    [Test]
    public async Task ReadGames_CommentWithTagLineAndEscapeLineThatCloses_KeepsThemInTheComment()
    {
        const string pgn = """
            [Event "First"]

            1. e4 {note

            [Event "inside"]
            % not an escape line

            end} e5 *

            [Event "Second"]

            1. d4 *
            """;

        var entries = Read(pgn);
        var first = entries[0].Parse();

        await Assert.That(entries.Select(entry => entry.Headers["Event"]))
            .IsEquivalentTo(new[] { "First", "Second" }, CollectionOrdering.Matching);
        await Assert.That(first.Mainline.Count).IsEqualTo(2);
        await Assert.That(first.Comments[0]).IsEqualTo("note\n\n[Event \"inside\"]\n% not an escape line\n\nend");
        await Assert.That(entries[1].Parse().Mainline.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ReadGames_CommentBetweenGamesWithTagLineAfterBlankLine_IsSkipped()
    {
        const string pgn = """
            [Event "First"]

            1. e4 * {a comment between games

            [a bracket line inside it]
            that closes}
            [Event "Second"]

            1. d4 *
            """;

        var entries = Read(pgn);

        await Assert.That(entries.Select(entry => entry.Headers["Event"]))
            .IsEquivalentTo(new[] { "First", "Second" }, CollectionOrdering.Matching);
        await Assert.That(entries.Select(entry => entry.Parse().Mainline.Count))
            .IsEquivalentTo(new[] { 1, 1 }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task ReadGames_UnclosedCommentThenTagSectionToEndOfSource_ReadsHeldLinesAsNextGame()
    {
        const string pgn = """
            [Event "Unclosed"]

            1. e4 {this comment never closes

            [Event "Next"]
            % an escape line
            [Site "Here"]

            1. d4 *
            """;

        var entries = Read(pgn);

        await Assert.That(entries.Count).IsEqualTo(2);
        await Assert.That(entries[0].TryParse(out _)).IsFalse();
        await Assert.That(entries[1].Headers["Event"]).IsEqualTo("Next");
        await Assert.That(entries[1].Headers["Site"]).IsEqualTo("Here");
        await Assert.That(entries[1].Parse().Mainline.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ReadGames_UnclosedCommentsInConsecutiveGames_EndsEachGameAtNextTagSection()
    {
        const string pgn = """
            [Event "A"]

            1. e4 {this comment never closes

            [Event "B"]

            1. d4 {nor does this one

            [Event "C"]

            1. c4 *
            """;

        var entries = Read(pgn);

        await Assert.That(entries.Select(entry => entry.Headers["Event"]))
            .IsEquivalentTo(new[] { "A", "B", "C" }, CollectionOrdering.Matching);
        await Assert.That(entries.Select(entry => entry.TryParse(out _)))
            .IsEquivalentTo(new[] { false, false, true }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task ReadGames_UnclosedCommentBeforeGamesWithoutBraces_YieldsItAndTheNextGameAtTheSecondTagLine()
    {
        const int gameCount = 1_000;
        const string unclosed = "[Event \"Unclosed\"]\n\n1. e4 {this comment never closes\n\n";
        const string game = "[Event \"Generated\"]\n[Result \"1-0\"]\n\n1. e4 e5 1-0\n\n";
        var source = new LineCountingReader(unclosed + string.Concat(Enumerable.Repeat(game, gameCount)));
        var linesThroughSecondTagLine = unclosed.AsSpan().Count('\n') + game.AsSpan().Count('\n') + 1;
        var linesReadAtEntry = new List<int>();
        var entries = new List<PgnEntry>();

        foreach (var entry in Pgn.ReadGames(source))
        {
            linesReadAtEntry.Add(source.LinesRead);
            entries.Add(entry);
        }

        await Assert.That(linesReadAtEntry[0]).IsEqualTo(linesThroughSecondTagLine);
        await Assert.That(linesReadAtEntry[1]).IsEqualTo(linesThroughSecondTagLine);
        await Assert.That(entries.Count).IsEqualTo(gameCount + 1);
        await Assert.That(entries[0].TryParse(out _)).IsFalse();
        await Assert.That(entries.Skip(1).All(entry => entry.TryParse(out _))).IsTrue();
    }

    [Test]
    public async Task ReadGames_GameWithoutResult_EndsAtNextTagLine()
    {
        const string pgn = """
            [Event "First"]

            1. e4 e5
            [Event "Second"]

            1. d4 *
            """;

        var entries = Read(pgn);
        var first = entries[0].Parse();

        await Assert.That(entries.Count).IsEqualTo(2);
        await Assert.That(first.Mainline.Count).IsEqualTo(2);
        await Assert.That(first.Result).IsEqualTo(PgnResult.Unknown);
        await Assert.That(entries[1].Headers["Event"]).IsEqualTo("Second");
        await Assert.That(entries[1].Parse().Mainline.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ReadGames_ResultTokenInsideVariationOrComment_DoesNotEndGame()
    {
        var entries = Read("1. e4 (1. d4 d5 1-0) e5 {drawn 1/2-1/2} 2. Nf3 *");
        var record = entries[0].Parse();

        await Assert.That(entries.Count).IsEqualTo(1);
        await Assert.That(record.Mainline.Count).IsEqualTo(3);
        await Assert.That(record.Result).IsEqualTo(PgnResult.Unknown);
    }

    [Test]
    public async Task ReadGames_TextAfterResultOnSameLine_StartsNextEntry()
    {
        var entries = Read("1. e4 1-0 1... e5");
        var first = entries[0].Parse();

        await Assert.That(entries.Count).IsEqualTo(2);
        await Assert.That(first.Mainline.Count).IsEqualTo(1);
        await Assert.That(first.Result).IsEqualTo(PgnResult.WhiteWins);
        await Assert.That(entries[1].TryParse(out _)).IsFalse();
    }

    [Test]
    public async Task ReadGames_CommentsBetweenGames_AreSkipped()
    {
        const string pgn = """
            ; exported by a tournament manager
            {file preamble}
            [Event "First"]

            1. e4 * {trailing comment}
            ; between games
            {a comment
            over two lines}
            [Event "Second"]

            1. d4 *
            {closing comment}
            """;

        var entries = Read(pgn);

        await Assert.That(entries.Select(entry => entry.Headers["Event"]))
            .IsEquivalentTo(new[] { "First", "Second" }, CollectionOrdering.Matching);
        await Assert.That(entries.Select(entry => entry.Parse().Mainline.Count))
            .IsEquivalentTo(new[] { 1, 1 }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task ReadGames_UnclosedCommentBetweenGames_IsSkippedAtNextTagSection()
    {
        const string pgn = """
            [Event "First"]

            1. e4 * {this comment never closes
            2. Nf3 1-0

            [Event "Second"]

            1. d4 *
            """;

        var entries = Read(pgn);

        await Assert.That(entries.Select(entry => entry.Headers["Event"]))
            .IsEquivalentTo(new[] { "First", "Second" }, CollectionOrdering.Matching);
        await Assert.That(entries[0].Parse().Mainline.Count).IsEqualTo(1);
        await Assert.That(entries[1].Parse().Mainline.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ReadGames_EscapeLines_AreSkipped()
    {
        const string pgn = """
            % written by a tournament manager
            [Event "Only"]
            % between tag pairs
            [Site "Here"]

            1. e4 e5
            % inside the movetext
            2. Nf3 *
            """;

        var entries = Read(pgn);

        await Assert.That(entries.Count).IsEqualTo(1);
        await Assert.That(entries[0].Headers["Event"]).IsEqualTo("Only");
        await Assert.That(entries[0].Headers["Site"]).IsEqualTo("Here");
        await Assert.That(entries[0].Parse().Mainline.Count).IsEqualTo(3);
    }

    [Test]
    public async Task ReadGames_TagsWithoutMovetext_YieldsEntryWithNoMoves()
    {
        const string pgn = """
            [Event "Forfeit"]
            [Result "1-0"]

            [Event "Played"]

            1. e4 *

            [Event "Adjourned"]
            """;

        var entries = Read(pgn);
        var forfeit = entries[0].Parse();

        await Assert.That(entries.Select(entry => entry.Headers["Event"]))
            .IsEquivalentTo(new[] { "Forfeit", "Played", "Adjourned" }, CollectionOrdering.Matching);
        await Assert.That(forfeit.Mainline.Count).IsEqualTo(0);
        await Assert.That(forfeit.Result).IsEqualTo(PgnResult.WhiteWins);
        await Assert.That(entries[1].Parse().Mainline.Count).IsEqualTo(1);
        await Assert.That(entries[2].Parse().Mainline.Count).IsEqualTo(0);
    }

    [Test]
    public async Task ReadGames_DuplicateTag_KeepsFirstValueAndFailsParse()
    {
        const string pgn = """
            [Event "First value"]
            [Event "Second value"]

            1. e4 *
            """;

        var entry = Read(pgn).Single();
        var exception = Assert.Throws<ArgumentException>(() => entry.Parse());

        await Assert.That(entry.Headers["Event"]).IsEqualTo("First value");
        await Assert.That(exception).IsNotNull();
        await Assert.That(entry.TryParse(out _)).IsFalse();
    }

    [Test]
    public async Task ReadGames_MalformedTag_ReadsOtherTagsAndFailsParse()
    {
        const string pgn = """
            [Event "Broken"]
            [Site "Here" and more]
            [Round "3"]

            1. e4 *

            [Event "Next"]

            1. d4 *
            """;

        var entries = Read(pgn);
        var exception = Assert.Throws<ArgumentException>(() => entries[0].Parse());

        await Assert.That(entries.Count).IsEqualTo(2);
        await Assert.That(entries[0].Headers["Event"]).IsEqualTo("Broken");
        await Assert.That(entries[0].Headers["Round"]).IsEqualTo("3");
        await Assert.That(entries[0].Headers.ContainsKey("Site")).IsFalse();
        await Assert.That(exception).IsNotNull();
        await Assert.That(entries[0].TryParse(out _)).IsFalse();
        await Assert.That(entries[1].Parse().Mainline.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ReadGames_TagPairSplitAcrossLines_ReadsOnePair()
    {
        const string pgn = "[Event\n\n\"Split\"\n]\n[Site \"Here\"]\n\n1. e4 *";

        var entry = Read(pgn).Single();

        await Assert.That(entry.Headers["Event"]).IsEqualTo("Split");
        await Assert.That(entry.Headers["Site"]).IsEqualTo("Here");
        await Assert.That(entry.Parse().Mainline.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ReadGames_UnclosedTagPair_FailsThatEntryAndReadsTheNext()
    {
        const string pgn = """
            [Event "Unclosed"

            [Event "Next"]

            1. d4 *

            [Event "Cut off"
            """;

        var entries = Read(pgn);
        var exception = Assert.Throws<ArgumentException>(() => entries[0].Parse());

        await Assert.That(entries.Count).IsEqualTo(3);
        await Assert.That(exception).IsNotNull();
        await Assert.That(entries[0].TryParse(out _)).IsFalse();
        await Assert.That(entries[1].Headers["Event"]).IsEqualTo("Next");
        await Assert.That(entries[1].Parse().Mainline.Count).IsEqualTo(1);
        await Assert.That(entries[2].TryParse(out _)).IsFalse();
    }

    [Test]
    public async Task ReadGames_UnsupportedVariant_ListsHeaderAndParseThrowsNotSupported()
    {
        const string pgn = """
            [Event "Crazyhouse"]
            [Variant "Crazyhouse"]

            1. e4 *
            """;

        var entry = Read(pgn).Single();
        var exception = Assert.Throws<NotSupportedException>(() => entry.Parse());

        await Assert.That(entry.Headers["Variant"]).IsEqualTo("Crazyhouse");
        await Assert.That(exception).IsNotNull();
        await Assert.That(entry.TryParse(out _)).IsFalse();
    }

    [Test]
    [Arguments("")]
    [Arguments(" \n\n\t\n")]
    [Arguments("{only a comment}\n; a line comment\n% an escape line\n{and a comment that never closes")]
    public async Task ReadGames_EmptySource_YieldsNothing(string pgn)
    {
        var entries = Read(pgn);

        await Assert.That(entries.Count).IsEqualTo(0);
    }

    [Test]
    public async Task ReadGames_NullReader_ThrowsBeforeEnumeration()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => Pgn.ReadGames(null!));

        await Assert.That(exception.ParamName).IsEqualTo("reader");
    }

    [Test]
    public async Task ReadGames_FenTagAndIllegalMoves_ReadsRawHeadersWithoutPlayingTheGame()
    {
        const string pgn = """
            [Event "Unplayable"]
            [FEN "8/8/8/8/8/8/8/8 w - -"]

            1. Qh7 Kz9 *

            [Event "Next"]

            1. e4 *
            """;

        var entries = Read(pgn);

        await Assert.That(entries.Count).IsEqualTo(2);
        await Assert.That(entries[0].Headers["FEN"]).IsEqualTo("8/8/8/8/8/8/8/8 w - -");
        await Assert.That(entries[0].Headers.ContainsKey("SetUp")).IsFalse();
        await Assert.That(entries[0].TryParse(out _)).IsFalse();
        await Assert.That(entries[1].Headers["Event"]).IsEqualTo("Next");
    }

    [Test]
    public async Task ReadGames_FourFieldFenTag_KeepsValueVerbatim()
    {
        const string pgn = "[FEN \"8/8/8/8/8/8/4K3/7k w - -\"]\n\n1. Kf2 *";

        var entry = Read(pgn).Single();
        var record = entry.Parse();

        await Assert.That(entry.Headers["FEN"]).IsEqualTo("8/8/8/8/8/8/4K3/7k w - -");
        await Assert.That(entry.Headers.Count).IsEqualTo(1);
        await Assert.That(record.Headers["FEN"]).IsEqualTo("8/8/8/8/8/8/4K3/7k w - - 0 1");
        await Assert.That(record.Headers["SetUp"]).IsEqualTo("1");
    }

    [Test]
    public async Task ReadGames_HundredThousandGeneratedGames_YieldsEachGameBeforeReadingPastIt()
    {
        const int gameCount = 100_000;
        var source = new GeneratedGames(gameCount);
        var games = 0;
        var linesReadPastYieldedGame = 0;

        foreach (var entry in Pgn.ReadGames(source))
        {
            games++;
            linesReadPastYieldedGame = Math.Max(
                linesReadPastYieldedGame,
                source.LinesRead - GeneratedGames.LinesThroughResultOf(games));
        }

        await Assert.That(games).IsEqualTo(gameCount);
        await Assert.That(linesReadPastYieldedGame).IsEqualTo(0);
    }

    [Test]
    public async Task Parse_EntryWhoseTagsNeedNormalizing_LeavesItsHeadersAsWritten()
    {
        var entry = Read("[Event \"x\"]\n[SetUp \"1\"]\n\n1. e4 1-0").Single();

        var record = entry.Parse();
        var again = entry.Parse();

        await Assert.That(entry.Headers.Keys).IsEquivalentTo(new[] { "Event", "SetUp" }, CollectionOrdering.Matching);
        await Assert.That(record.Headers.Keys).IsEquivalentTo(new[] { "Event", "Result" }, CollectionOrdering.Any);
        await Assert.That(record.Headers["Result"]).IsEqualTo("1-0");
        await Assert.That(again.Headers.Keys).IsEquivalentTo(record.Headers.Keys, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_EntryWithComments_ReturnsComments()
    {
        const string pgn = """
            [Event "Engine match"]

            1. e4 {+0.35/18 1.2s} e5 {-0.20/17 0.9s} 2. Nf3 *

            [Event "Next"]

            1. d4 {book} *
            """;

        var entries = Read(pgn);

        await Assert.That(entries[0].Parse().Comments)
            .IsEquivalentTo(new string?[] { "+0.35/18 1.2s", "-0.20/17 0.9s", null }, CollectionOrdering.Matching);
        await Assert.That(entries[1].Parse().Comments)
            .IsEquivalentTo(new string?[] { "book" }, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("1. e4 {+0.35/18 1.2s} e5 {-0.20/17 0.9s} *")]
    [Arguments("[FEN \"8/8/8/8/8/8/4K3/7k w - - 0 1\"]\n\n1. Kf2 *")]
    [Arguments("[Event \"x\"]\n[Result \"1-0\"]\n\n1. e4! (1. d4 d5) e5 $1 1-0 {trailing}")]
    [Arguments("[Event \"x\"]\r\n[Result \"*\"]\r\n\r\n1. e4 e5\r\n2. Nf3 *\r\n")]
    public async Task Parse_SingleGameEntry_MatchesPgnParse(string pgn)
    {
        var expected = Pgn.Parse(pgn);

        var actual = Read(pgn).Single().Parse();

        await Assert.That(Pgn.Format(actual)).IsEqualTo(Pgn.Format(expected));
        await Assert.That(actual.Comments).IsEquivalentTo(expected.Comments, CollectionOrdering.Matching);
    }

    private static List<PgnEntry> Read(string pgn)
    {
        return Pgn.ReadGames(new StringReader(pgn)).ToList();
    }

    private sealed class GeneratedGames(int gameCount) : TextReader
    {
        private static readonly string[] GameLines =
        [
            "[Event \"Generated\"]",
            "[Result \"1-0\"]",
            "",
            "1. e4 e5 2. Nf3 1-0",
            "",
        ];

        internal int LinesRead { get; private set; }

        internal static int LinesThroughResultOf(int game) => (game * GameLines.Length) - 1;

        public override string? ReadLine()
        {
            return LinesRead == gameCount * GameLines.Length
                ? null
                : GameLines[LinesRead++ % GameLines.Length];
        }

        public override int Read() => throw new NotSupportedException();

        public override int Peek() => throw new NotSupportedException();

        public override int Read(char[] buffer, int index, int count) => throw new NotSupportedException();

        public override string ReadToEnd() => throw new NotSupportedException();
    }

    private sealed class LineCountingReader(string text) : StringReader(text)
    {
        internal int LinesRead { get; private set; }

        public override string? ReadLine()
        {
            var line = base.ReadLine();
            if (line is not null)
            {
                LinesRead++;
            }

            return line;
        }
    }
}
