using System.Buffers.Binary;

namespace ChessLite.Benchmarks;

internal static class SampleBooks
{
    internal const int EntrySize = 16;
    private const int FillerEntryCount = 1 << 20;
    private const int FillerSeed = 100;

    internal static byte[] ReferenceBookAmongFillerEntries()
    {
        var reference = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestData", "Polyglot", "reference.bin"));
        var book = new byte[reference.Length + FillerEntryCount * EntrySize];
        reference.CopyTo(book, 0);
        new Random(FillerSeed).NextBytes(book.AsSpan(reference.Length));
        return book
            .Chunk(EntrySize)
            .OrderBy(entry => BinaryPrimitives.ReadUInt64BigEndian(entry))
            .SelectMany(entry => entry)
            .ToArray();
    }
}
