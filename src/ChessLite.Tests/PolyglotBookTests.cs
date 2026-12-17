using System.Text.Json;
using ChessLite.Parsing;

namespace ChessLite.Tests;

public class PolyglotBookTests
{
    private const int EntrySize = 16;
    private const string AfterOneAThree = "rnbqkbnr/pppppppp/8/8/8/P7/1PPPPPPP/RNBQKBNR b KQkq - 0 1";

    private static readonly string ReferenceDirectory = Path.Combine(AppContext.BaseDirectory, "TestData", "Polyglot");
    private static readonly string ReferenceBook = Path.Combine(ReferenceDirectory, "reference.bin");

    public static IEnumerable<Func<BookCase>> ReferenceCases() =>
        File.ReadLines(Path.Combine(ReferenceDirectory, "reference.jsonl"))
            .Select(BookCase.Parse)
            .Select(reference => (Func<BookCase>)(() => reference));

    [Test]
    [MethodDataSource(nameof(ReferenceCases))]
    public async Task WriteEntries_ReferencePosition_MatchesPythonChess(BookCase reference)
    {
        using var book = PolyglotBook.Open(ReferenceBook);
        var entries = new PolyglotEntry[Move.MaxLegalMoves];

        var count = book.WriteEntries(Fen.Parse(reference.Fen), entries);

        var actual = entries[..count].Select(entry => Describe(Uci.Format(entry.Move, chess960: true), entry.Weight, entry.Learn));
        var expected = reference.Entries.Select(entry => Describe(entry.Move, entry.Weight, entry.Learn));
        await Assert.That(string.Join(' ', actual)).IsEqualTo(string.Join(' ', expected));
    }

    [Test]
    public async Task WriteEntries_PositionNotInBook_ReturnsZero()
    {
        using var book = PolyglotBook.Open(ReferenceBook);

        var count = book.WriteEntries(Fen.Parse(AfterOneAThree), new PolyglotEntry[Move.MaxLegalMoves]);

        await Assert.That(count).IsEqualTo(0);
    }

    [Test]
    public async Task WriteEntries_AfterWarmup_DoesNotAllocate()
    {
        using var book = PolyglotBook.Open(ReferenceBook);
        var position = Fen.Parse(KnownFens.Initial);
        var entries = new PolyglotEntry[Move.MaxLegalMoves];
        var count = 0;

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1_000, () => count = book.WriteEntries(position, entries));

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(count).IsEqualTo(5);
    }

    [Test]
    public async Task WriteEntries_SpanTooShort_ThrowsArgumentException()
    {
        using var book = PolyglotBook.Open(ReferenceBook);
        var position = Fen.Parse(KnownFens.Initial);

        var exception = Assert.Throws<ArgumentException>(() => book.WriteEntries(position, new PolyglotEntry[4]));

        await Assert.That(exception?.ParamName).IsEqualTo("entries");
    }

    [Test]
    public async Task WriteEntries_AfterDispose_ThrowsObjectDisposedException()
    {
        var book = PolyglotBook.Open(ReferenceBook);
        book.Dispose();
        var position = Fen.Parse(KnownFens.Initial);

        var exception = Assert.Throws<ObjectDisposedException>(() => book.WriteEntries(position, new PolyglotEntry[Move.MaxLegalMoves]));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task Open_EmptyFile_ReturnsBookWithNoEntries()
    {
        using var directory = new TempDirectory();
        using var book = PolyglotBook.Open(directory.Write("empty.bin", []));

        var count = book.WriteEntries(Fen.Parse(KnownFens.Initial), new PolyglotEntry[Move.MaxLegalMoves]);

        await Assert.That(count).IsEqualTo(0);
    }

    [Test]
    public async Task Open_SizeNotMultipleOfEntrySize_ThrowsInvalidDataException()
    {
        using var directory = new TempDirectory();
        var truncated = File.ReadAllBytes(ReferenceBook)[..(EntrySize * 2 + 1)];
        var path = directory.Write("truncated.bin", truncated);

        var exception = Assert.Throws<InvalidDataException>(() => PolyglotBook.Open(path).Dispose());

        await Assert.That(exception).IsNotNull();
    }

    private static string Describe(string move, ushort weight, uint learn) => $"{move}/{weight}/{learn}";

    public sealed record BookCaseEntry(string Move, ushort Weight, uint Learn);

    public sealed record BookCase(string Fen, IReadOnlyList<BookCaseEntry> Entries)
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        internal static BookCase Parse(string line) =>
            JsonSerializer.Deserialize<BookCase>(line, JsonOptions) ?? throw new FormatException($"Not a book case: {line}");

        public override string ToString() => Fen;
    }
}
