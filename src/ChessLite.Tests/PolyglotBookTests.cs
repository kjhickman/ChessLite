using System.Runtime;
using System.Text.Json;
using ChessLite.Parsing;
using TUnit.Assertions.Enums;

namespace ChessLite.Tests;

public class PolyglotBookTests
{
    private const int EntrySize = PolyglotBytes.EntrySize;
    private const ulong InitialKey = 0x463B96181691FC9CUL;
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

    [Test]
    [MethodDataSource(nameof(ReferenceCases))]
    public async Task WriteEntries_LoadedReferencePosition_MatchesPythonChess(BookCase reference)
    {
        using var stream = File.OpenRead(ReferenceBook);
        var book = PolyglotBook.Load(stream);
        var entries = new PolyglotEntry[Move.MaxLegalMoves];

        var count = book.WriteEntries(Fen.Parse(reference.Fen), entries);

        var actual = entries[..count].Select(entry => Describe(Uci.Format(entry.Move, chess960: true), entry.Weight, entry.Learn));
        var expected = reference.Entries.Select(entry => Describe(entry.Move, entry.Weight, entry.Learn));
        await Assert.That(string.Join(' ', actual)).IsEqualTo(string.Join(' ', expected));
    }

    [Test]
    public async Task WriteEntries_LoadedBook_SkipsIllegalEntriesAndKeepsWeightZeroInFileOrder()
    {
        var book = Load(PolyglotBytes.Book(
            new RawBookEntry(InitialKey, "e2e4", 2),
            new RawBookEntry(InitialKey, "e2e5", 5),
            new RawBookEntry(InitialKey, "a1a1", 9),
            new RawBookEntry(InitialKey, "g1f3", 0),
            new RawBookEntry(InitialKey, "d2d4", 1)));

        var entries = new PolyglotEntry[Move.MaxLegalMoves];
        var count = book.WriteEntries(Fen.Parse(KnownFens.Initial), entries);

        await Assert.That(entries[..count].Select(entry => Describe(entry.Move.ToString(), entry.Weight, entry.Learn)))
            .IsEquivalentTo(["e2e4/2/0", "g1f3/0/0", "d2d4/1/0"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task WriteEntries_LoadedBookAfterDispose_ThrowsObjectDisposedException()
    {
        var book = Load(PolyglotBytes.Book(new RawBookEntry(InitialKey, "e2e4", 1)));
        book.Dispose();
        var position = Fen.Parse(KnownFens.Initial);

        var exception = Assert.Throws<ObjectDisposedException>(() => book.WriteEntries(position, new PolyglotEntry[Move.MaxLegalMoves]));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task Load_EmptyStream_ReturnsBookWithNoEntries()
    {
        var book = Load([]);

        var count = book.WriteEntries(Fen.Parse(KnownFens.Initial), new PolyglotEntry[Move.MaxLegalMoves]);

        await Assert.That(count).IsEqualTo(0);
    }

    [Test]
    public async Task Load_StreamPastItsStart_ReadsFromItsPosition()
    {
        using var stream = new MemoryStream([.. new byte[3], .. PolyglotBytes.Book(new RawBookEntry(InitialKey, "e2e4", 1))]);
        stream.Position = 3;

        var book = PolyglotBook.Load(stream);

        await Assert.That(CountEntries(book, KnownFens.Initial)).IsEqualTo(1);
    }

    [Test]
    public async Task Load_UnseekableStream_ReadsEveryEntry()
    {
        var bytes = PolyglotBytes.Book(new RawBookEntry(InitialKey, "e2e4", 1), new RawBookEntry(InitialKey, "d2d4", 1));
        using var stream = new UnseekableStream(bytes);

        var book = PolyglotBook.Load(stream);

        await Assert.That(CountEntries(book, KnownFens.Initial)).IsEqualTo(2);
    }

    [Test]
    public async Task Load_UnseekableStreamLongerThanOneCopyChunk_ReadsTheSameEntriesAsSeekable()
    {
        var startMoves = Fen.Parse(KnownFens.Initial).GetLegalMoves();
        var bytes = PolyglotBytes.Book(
        [
            .. Enumerable.Range(1, 4090).Select(key => new RawBookEntry((ulong)key, "e2e4", 1)),
            .. startMoves.Select((move, index) => new RawBookEntry(InitialKey, move.ToString(), (ushort)(index + 1))),
            .. Enumerable.Range(1, 100).Select(key => new RawBookEntry(ulong.MaxValue - (ulong)(100 - key), "e2e4", 1)),
        ]);
        using var unseekable = new UnseekableStream(bytes);

        var fromUnseekable = Describe(PolyglotBook.Load(unseekable), KnownFens.Initial);

        await Assert.That(bytes.Length).IsGreaterThan(1 << 16);
        await Assert.That(fromUnseekable).IsEquivalentTo(Describe(Load(bytes), KnownFens.Initial), CollectionOrdering.Matching);
        await Assert.That(fromUnseekable.Count).IsEqualTo(startMoves.Length);
    }

    [Test]
    public async Task WriteEntries_LoadedBookAfterCompactingFullGc_ReturnsTheSameEntriesAsOpen()
    {
        _ = AllocateFilledArrays();
        var loaded = Load(File.ReadAllBytes(ReferenceBook));
        var survivors = AllocateFilledArrays();
        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        var allocatedAfterCollect = AllocateFilledArrays();
        using var opened = PolyglotBook.Open(ReferenceBook);

        var mismatches = ReferenceCases()
            .Select(reference => reference().Fen)
            .Where(fen => !Describe(loaded, fen).SequenceEqual(Describe(opened, fen)))
            .ToList();

        GC.KeepAlive(survivors);
        GC.KeepAlive(allocatedAfterCollect);
        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task Load_PartialEntry_ThrowsInvalidDataException()
    {
        byte[] bytes = [.. PolyglotBytes.Book(new RawBookEntry(InitialKey, "e2e4", 1)), 0];

        var exception = Assert.Throws<InvalidDataException>(() => Load(bytes));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task Load_KeysThatGoDown_ThrowsInvalidDataException()
    {
        var bytes = PolyglotBytes.Book(new RawBookEntry(2, "e2e4", 1), new RawBookEntry(1, "e2e4", 1));

        var exception = Assert.Throws<InvalidDataException>(() => Load(bytes));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task Load_MaxLegalMovesEntriesForOneKey_Loads()
    {
        var bytes = PolyglotBytes.Book([.. Enumerable.Repeat(new RawBookEntry(InitialKey, "e2e4", 1), Move.MaxLegalMoves)]);

        var book = Load(bytes);

        await Assert.That(CountEntries(book, KnownFens.Initial)).IsEqualTo(Move.MaxLegalMoves);
    }

    [Test]
    public async Task Load_MoreEntriesForOneKeyThanMaxLegalMoves_ThrowsInvalidDataException()
    {
        var bytes = PolyglotBytes.Book(
        [
            new RawBookEntry(1, "e2e4", 1),
            .. Enumerable.Repeat(new RawBookEntry(InitialKey, "e2e4", 1), Move.MaxLegalMoves + 1),
            new RawBookEntry(ulong.MaxValue, "e2e4", 1),
        ]);

        var exception = Assert.Throws<InvalidDataException>(() => Load(bytes));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task Load_StreamThatCannotRead_ThrowsArgumentException()
    {
        using var directory = new TempDirectory();
        using var stream = new FileStream(Path.Combine(directory.Path, "book.bin"), FileMode.Create, FileAccess.Write);

        var exception = Assert.Throws<ArgumentException>(() => PolyglotBook.Load(stream));

        await Assert.That(exception?.ParamName).IsEqualTo("stream");
    }

    [Test]
    public async Task Load_StreamLongerThanTheLargestArray_ThrowsInvalidDataExceptionPointingToOpen()
    {
        using var stream = new UnreadableStream(((long)Array.MaxLength / EntrySize + 1) * EntrySize);

        var exception = Assert.Throws<InvalidDataException>(() => PolyglotBook.Load(stream));

        await Assert.That(exception?.Message).Contains(nameof(PolyglotBook.Open));
    }

    [Test]
    public async Task Load_SeekableStreamWithPartialEntry_ThrowsInvalidDataExceptionWithoutReading()
    {
        using var stream = new UnreadableStream(EntrySize * 1000 + 1);

        var exception = Assert.Throws<InvalidDataException>(() => PolyglotBook.Load(stream));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task Load_FileReplacedThenDeleted_BookKeepsTheEntriesItLoaded()
    {
        using var directory = new TempDirectory();
        var path = directory.Write("book.bin", PolyglotBytes.Book(new RawBookEntry(InitialKey, "e2e4", 1)));
        var replacement = directory.Write("replacement.bin", PolyglotBytes.Book(new RawBookEntry(InitialKey, "d2d4", 1)));
        PolyglotBook loaded;
        using (var stream = File.OpenRead(path))
        {
            loaded = PolyglotBook.Load(stream);
        }

        File.Move(replacement, path, overwrite: true);
        PolyglotBook reloaded;
        using (var stream = File.OpenRead(path))
        {
            reloaded = PolyglotBook.Load(stream);
        }

        File.Delete(path);

        await Assert.That(FirstMove(loaded)).IsEqualTo("e2e4");
        await Assert.That(FirstMove(reloaded)).IsEqualTo("d2d4");

        static string FirstMove(PolyglotBook book)
        {
            var entries = new PolyglotEntry[Move.MaxLegalMoves];
            return book.WriteEntries(Fen.Parse(KnownFens.Initial), entries) == 1 ? entries[0].Move.ToString() : "none";
        }
    }

    private static PolyglotBook Load(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        return PolyglotBook.Load(stream);
    }

    private static int CountEntries(PolyglotBook book, string fen) =>
        book.WriteEntries(Fen.Parse(fen), new PolyglotEntry[Move.MaxLegalMoves]);

    private static string Describe(string move, ushort weight, uint learn) => $"{move}/{weight}/{learn}";

    private static List<string> Describe(PolyglotBook book, string fen)
    {
        var entries = new PolyglotEntry[Move.MaxLegalMoves];
        var count = book.WriteEntries(Fen.Parse(fen), entries);
        return [.. entries[..count].Select(entry => Describe(entry.Move.ToString(), entry.Weight, entry.Learn))];
    }

    private static List<byte[]> AllocateFilledArrays()
    {
        var arrays = new List<byte[]>();
        for (var index = 0; index < 10_000; index++)
        {
            var array = new byte[EntrySize * 8];
            array.AsSpan().Fill(0xAA);
            arrays.Add(array);
        }

        return arrays;
    }

    private sealed class UnseekableStream(byte[] bytes) : Stream
    {
        private readonly MemoryStream _inner = new(bytes);

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() { }
    }

    private sealed class UnreadableStream(long length) : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;
        public override long Length => length;
        public override long Position { get; set; }
        public override int Read(byte[] buffer, int offset, int count) => throw new InvalidOperationException("A stream Load rejects by its length must not be read.");
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() { }
    }

    public sealed record BookCaseEntry(string Move, ushort Weight, uint Learn);

    public sealed record BookCase(string Fen, IReadOnlyList<BookCaseEntry> Entries)
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        internal static BookCase Parse(string line) =>
            JsonSerializer.Deserialize<BookCase>(line, JsonOptions) ?? throw new FormatException($"Not a book case: {line}");

        public override string ToString() => Fen;
    }
}
