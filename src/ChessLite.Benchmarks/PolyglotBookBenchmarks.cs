using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

public class PolyglotBookBenchmarks
{
    public static IEnumerable<BookScenario> BookScenarios =>
    [
        new BookScenario("StartingPosition", "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", EntryCount: 5),
        new BookScenario("CastleKingTakesRook", "r1bqk2r/pppp1ppp/2n2n2/2b1p3/2B1P3/3P1N2/PPP2PPP/RNBQK2R w KQkq - 1 5", EntryCount: 3),
        new BookScenario("NotInBook", "rnbqkbnr/pppppppp/8/8/8/P7/1PPPPPPP/RNBQKBNR b KQkq - 0 1", EntryCount: 0),
    ];

    public enum BookFactory
    {
        Open,
        Load,
    }

    [ParamsSource(nameof(BookScenarios))]
    public BookScenario Scenario { get; set; } = null!;

    [Params(BookFactory.Open, BookFactory.Load)]
    public BookFactory Factory { get; set; }

    private readonly PolyglotEntry[] _entries = new PolyglotEntry[Move.MaxLegalMoves];
    private string _bookPath = null!;
    private PolyglotBook _book = null!;
    private Position _position = null!;

    [GlobalSetup]
    public void Setup()
    {
        _bookPath = Path.GetTempFileName();
        File.WriteAllBytes(_bookPath, SampleBooks.ReferenceBookAmongFillerEntries());
        _book = Factory == BookFactory.Open ? PolyglotBook.Open(_bookPath) : LoadBook(_bookPath);
        _position = Fen.Parse(Scenario.Fen);
        var count = _book.WriteEntries(_position, _entries);
        if (count != Scenario.EntryCount)
        {
            throw new InvalidOperationException($"{Scenario.Label} has {count} book entries, expected {Scenario.EntryCount}.");
        }
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _book.Dispose();
        File.Delete(_bookPath);
    }

    [Benchmark]
    public int WriteEntries()
    {
        return _book.WriteEntries(_position, _entries);
    }

    private static PolyglotBook LoadBook(string path)
    {
        using var stream = File.OpenRead(path);
        return PolyglotBook.Load(stream);
    }

    public sealed record BookScenario(string Label, string Fen, int EntryCount) : Scenario(Label);
}
