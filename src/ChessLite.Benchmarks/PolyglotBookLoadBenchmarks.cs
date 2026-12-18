using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

public class PolyglotBookLoadBenchmarks
{
    private const int StartingPositionEntryCount = 5;

    private readonly PolyglotEntry[] _entries = new PolyglotEntry[Move.MaxLegalMoves];
    private MemoryStream _stream = null!;

    [GlobalSetup]
    public void Setup()
    {
        _stream = new MemoryStream(SampleBooks.ReferenceBookAmongFillerEntries(), writable: false);
        var count = Load().WriteEntries(new Position(), _entries);
        if (count != StartingPositionEntryCount)
        {
            throw new InvalidOperationException($"The loaded book has {count} entries for the starting position, expected {StartingPositionEntryCount}.");
        }
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _stream.Dispose();
    }

    [Benchmark]
    public PolyglotBook Load()
    {
        _stream.Position = 0;
        return PolyglotBook.Load(_stream);
    }
}
