using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

public class PolyglotBookBuilderBenchmarks
{
    private readonly List<(Position Position, Move Move)> _plies = [];
    private readonly PolyglotBookBuilder _gameBook = new();
    private readonly PolyglotBookBuilder _everyMoveBook = new();
    private int _everyMoveEntryCount;

    [GlobalSetup]
    public void Setup()
    {
        var game = new Game();
        foreach (var uci in SampleGames.LongGame)
        {
            var position = game.Position.Clone();
            var move = position.TryParseUciMove(uci, out var parsed) ? parsed : throw new InvalidOperationException($"{uci} is not legal.");
            _plies.Add((position, move));
            _gameBook.Add(position, move);
            foreach (var legal in position.GetLegalMoves())
            {
                _everyMoveBook.Add(position, legal);
                _everyMoveEntryCount++;
            }

            game.MakeMove(move);
        }

        using var written = new MemoryStream();
        _everyMoveBook.WriteTo(written);
        if (written.Length != SampleBooks.EntrySize * _everyMoveEntryCount)
        {
            throw new InvalidOperationException($"The book is {written.Length} bytes, expected {SampleBooks.EntrySize * _everyMoveEntryCount}.");
        }
    }

    [Benchmark]
    public PolyglotBookBuilder AddGameAlreadyInBook()
    {
        foreach (var (position, move) in _plies)
        {
            _gameBook.Add(position, move);
        }

        return _gameBook;
    }

    [Benchmark]
    public void WriteEveryMoveOfAGame()
    {
        _everyMoveBook.WriteTo(Stream.Null);
    }
}
