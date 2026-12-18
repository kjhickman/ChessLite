using ChessLite.Parsing;
using TUnit.Assertions.Enums;

namespace ChessLite.Tests;

public class PolyglotBookBuilderTests
{
    private const string NeatChessBookHex =
        "0844931A6EF4B9A00195000200000000" + "1B7E13263FC0AB380F62000100000000" + "22B4E052F18FAB1D0052000200000000"
        + "463B96181691FC9C031C000300000000" + "463B96181691FC9C029A000100000000" + "463B96181691FC9C02DB000100000000"
        + "4B1376A17217EE1D0C28000100000000" + "54C31263E9AD3B4F0D2C000100000000" + "644D4AFE02564AEB0195000100000000"
        + "78CDA70E17837D9E015A000100000000" + "78CDA70E17837D9E0161000100000000" + "795AD4A75C75EA8B0FAD000100000000"
        + "823C9B50FD1141960D24000200000000" + "823C9B50FD1141960CA2000100000000" + "830EB9B20758D1DE0FAD000100000000"
        + "B663577DF5F241BB0107000100000000" + "BC6FFB0D4DBCC7C902DB000100000000" + "BF29A6086AB02BD60CEB000100000000"
        + "C8162C4989019AAB0FAD000100000000" + "CA18093C559E579B0D2C000100000000" + "D3207FEC0612D89D0E6A000200000000"
        + "D8E08D47AAA29048029A000100000000" + "D923F8F0336D29C40F59000100000000";

    private static readonly string[] NeatChessGames =
    [
        "1. e4 e5 2. Nf3 Nc6 3. Bc4 Bc5 4. O-O Nf6 *",
        "1. e4 e5 2. Nf3 Nc6 3. Bb5 a6 *",
        "1. d4 Nf6 2. c4 e6 3. Nc3 Bb4 *",
        "1. e4 c5 2. Nf3 d6 *",
        "1. c4 e6 2. d4 Nf6 3. Nc3 *",
    ];

    [Test]
    [Arguments(KnownFens.Initial)]
    [Arguments("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1")]
    [Arguments("r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 1")]
    [Arguments("1n2k3/P7/8/8/8/8/8/4K3 w - - 0 1")]
    [Arguments("4k3/8/8/8/8/8/p7/1N2K3 b - - 0 1")]
    [Arguments("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3")]
    [Arguments("rnbqkbnr/p1pppppp/8/8/PpP4P/8/1P1PPPP1/RNBQKBNR b KQkq c3 0 3")]
    [Arguments(KnownFens.Kiwipete)]
    [Arguments(KnownFens.CpwPosition5)]
    [Arguments("rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1")]
    [Arguments("1r4kr/pppppppp/8/8/8/8/PPPPPPPP/1R4KR w HBhb - 0 1")]
    public async Task WriteTo_EveryLegalMove_ReadsBackAsItself(string fen)
    {
        var position = Fen.Parse(fen);
        var legalMoves = position.GetLegalMoves();
        var builder = new PolyglotBookBuilder();
        foreach (var move in legalMoves)
        {
            builder.Add(position, move);
        }

        var entries = EntriesAt(Load(Write(builder)), position);

        await Assert.That(entries).IsEquivalentTo(legalMoves.Select(move => new PolyglotEntry(move, 1, 0)));
    }

    [Test]
    public async Task WriteTo_GamesNeatChessBuiltABookFrom_WritesTheBytesNeatChessWrote()
    {
        var builder = new PolyglotBookBuilder();
        AddGames(builder, NeatChessGames);

        await Assert.That(Convert.ToHexString(Write(builder))).IsEqualTo(NeatChessBookHex);
    }

    [Test]
    public async Task WriteTo_BookOfGames_ReadsTheSameThroughOpenAndLoad()
    {
        var builder = new PolyglotBookBuilder();
        var positions = AddGames(builder, [.. NeatChessGames, "1. e4 e5 2. Nf3 Nc6 3. Bc4 Bc5 4. O-O Nf6 5. d3 O-O *"]);
        using var directory = new TempDirectory();
        var path = directory.Write("book.bin", Write(builder));
        using var opened = PolyglotBook.Open(path);
        using var stream = File.OpenRead(path);
        var loaded = PolyglotBook.Load(stream);

        var missing = positions.Where(position => EntriesAt(loaded, position).Length == 0);
        var mismatches = positions.Where(position => !EntriesAt(opened, position).SequenceEqual(EntriesAt(loaded, position)));

        await Assert.That(missing.Select(Fen.Format)).IsEmpty();
        await Assert.That(mismatches.Select(Fen.Format)).IsEmpty();
    }

    [Test]
    public async Task WriteTo_MoreEntriesThanOneWriteChunk_ReadsBackEveryEntry()
    {
        var builder = new PolyglotBookBuilder();
        var positions = new List<Position>();
        foreach (var first in At().GetLegalMoves())
        {
            foreach (var second in At(first.ToString()).GetLegalMoves())
            {
                var afterSecond = At(first.ToString(), second.ToString());
                positions.Add(afterSecond);
                foreach (var third in afterSecond.GetLegalMoves())
                {
                    builder.Add(afterSecond, third);
                }
            }
        }

        var bytes = Write(builder);
        var book = Load(bytes);
        var mismatches = positions.Where(position =>
            !EntriesAt(book, position).ToHashSet().SetEquals(position.GetLegalMoves().Select(move => new PolyglotEntry(move, 1, 0))));

        await Assert.That(bytes.Length / PolyglotBytes.EntrySize).IsGreaterThan(4096);
        await Assert.That(mismatches.Select(Fen.Format)).IsEmpty();
    }

    [Test]
    public async Task WriteTo_MoveAddedByEachGame_WeighsAsManyGamesHeaviestFirstThenByMove()
    {
        var builder = new PolyglotBookBuilder();
        AddGames(builder, "1. e4 e5 *", "1. d4 d5 *", "1. e4 c5 *");

        var book = Load(Write(builder));

        await Assert.That(Describe(book, At())).IsEquivalentTo(["e2e4/2", "d2d4/1"], CollectionOrdering.Matching);
        await Assert.That(Describe(book, At("e2e4"))).IsEquivalentTo(["c7c5/1", "e7e5/1"], CollectionOrdering.Matching);
        await Assert.That(Describe(book, At("d2d4"))).IsEquivalentTo(["d7d5/1"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task WriteTo_Transpositions_ShareTheirPositionsEntries()
    {
        var builder = new PolyglotBookBuilder();
        AddGames(builder, "1. e4 e6 2. d4 d5 *", "1. d4 e6 2. e4 d5 *");

        var book = Load(Write(builder));

        await Assert.That(Describe(book, At("e2e4", "e7e6", "d2d4"))).IsEquivalentTo(["d7d5/2"]);
    }

    [Test]
    public async Task WriteTo_PositionWhoseHeaviestPasses65535_ScalesToFitNoneBelowOneAndOtherPositionsKeepTheirTotals()
    {
        var start = At();
        var afterC4 = At("c2c4");
        var builder = new PolyglotBookBuilder()
            .Add(start, Uci(start, "e2e4"), 100_000)
            .Add(start, Uci(start, "d2d4"), 50_000)
            .Add(start, Uci(start, "c2c4"))
            .Add(start, Uci(start, "g1f3"), 0)
            .Add(afterC4, Uci(afterC4, "c7c5"));

        var book = Load(Write(builder));

        await Assert.That(Describe(book, start))
            .IsEquivalentTo(["e2e4/65535", "d2d4/32767", "c2c4/1", "g1f3/0"], CollectionOrdering.Matching);
        await Assert.That(Describe(book, afterC4)).IsEquivalentTo(["c7c5/1"]);
    }

    [Test]
    public async Task WriteTo_WeightsAddedAcrossCalls_SumBeforeScaling()
    {
        var start = At();
        var builder = new PolyglotBookBuilder();
        for (var game = 0; game < 3; game++)
        {
            builder.Add(start, Uci(start, "e2e4"), 40_000).Add(start, Uci(start, "d2d4"), 20_000);
        }

        await Assert.That(Describe(Load(Write(builder)), start)).IsEquivalentTo(["e2e4/65535", "d2d4/32767"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task WriteTo_SameGamesInAnyOrder_WritesTheSameBytes()
    {
        string[] games = ["1. e4 e5 2. Nf3 *", "1. d4 Nf6 *", "1. e4 c5 2. Nf3 *", "1. c4 *"];
        var forward = new PolyglotBookBuilder();
        var backward = new PolyglotBookBuilder();
        AddGames(forward, games);
        AddGames(backward, [.. games.Reverse()]);

        await Assert.That(Write(backward)).IsEquivalentTo(Write(forward), CollectionOrdering.Matching);
    }

    [Test]
    public async Task WriteTo_CalledTwice_WritesTheSameBytes()
    {
        var builder = new PolyglotBookBuilder();
        AddGames(builder, NeatChessGames);

        var first = Write(builder);

        await Assert.That(Write(builder)).IsEquivalentTo(first, CollectionOrdering.Matching);
    }

    [Test]
    public async Task WriteTo_NothingAdded_WritesNoBytes()
    {
        await Assert.That(Write(new PolyglotBookBuilder())).IsEmpty();
    }

    [Test]
    public async Task WriteTo_StreamThatCannotWrite_ThrowsArgumentException()
    {
        using var stream = new MemoryStream([], writable: false);

        var exception = Assert.Throws<ArgumentException>(() => new PolyglotBookBuilder().WriteTo(stream));

        await Assert.That(exception?.ParamName).IsEqualTo("destination");
    }

    [Test]
    [Arguments("rnbqkbnr/pppp1ppp/8/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 0 1", "f3e5", "rnbqkbnr/pppppppp/8/8/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 0 1")]
    [Arguments(KnownFens.Initial, "e2e4", KnownFens.Kiwipete)]
    [Arguments("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", "e1g1", "r3k2r/8/8/8/8/8/8/R3K2R w Qkq - 0 1")]
    public async Task Add_MoveOfAnotherPosition_ThrowsArgumentException(string fromFen, string uci, string toFen)
    {
        var move = Uci(Fen.Parse(fromFen), uci);
        var builder = new PolyglotBookBuilder();

        var exception = Assert.Throws<ArgumentException>(() => builder.Add(Fen.Parse(toFen), move));

        await Assert.That(exception?.ParamName).IsEqualTo("move");
        await Assert.That(Write(builder)).IsEmpty();
    }

    [Test]
    public async Task Add_NullMove_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() => new PolyglotBookBuilder().Add(At(), Move.NullMove));

        await Assert.That(exception?.ParamName).IsEqualTo("move");
    }

    [Test]
    public async Task Add_NegativeWeight_ThrowsArgumentOutOfRangeException()
    {
        var start = At();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new PolyglotBookBuilder().Add(start, Uci(start, "e2e4"), -1));

        await Assert.That(exception?.ParamName).IsEqualTo("weight");
    }

    [Test]
    public async Task Add_MoveAlreadyAdded_DoesNotAllocate()
    {
        var position = Fen.Parse(KnownFens.Kiwipete);
        var castle = Uci(position, "e1g1");
        var builder = new PolyglotBookBuilder().Add(position, castle);

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1_000, () => builder.Add(position, castle));

        await Assert.That(allocated).IsEqualTo(0);
    }

    private static List<Position> AddGames(PolyglotBookBuilder builder, params string[] games)
    {
        var positions = new List<Position>();
        foreach (var record in games.Select(pgn => Pgn.Parse(pgn)))
        {
            var game = new Game(record.InitialPosition);
            foreach (var move in record.Mainline)
            {
                positions.Add(game.Position.Clone());
                builder.Add(game.Position, move);
                game.MakeMove(move);
            }
        }

        return positions;
    }

    private static byte[] Write(PolyglotBookBuilder builder)
    {
        using var stream = new MemoryStream();
        builder.WriteTo(stream);
        return stream.ToArray();
    }

    private static PolyglotBook Load(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        return PolyglotBook.Load(stream);
    }

    private static PolyglotEntry[] EntriesAt(PolyglotBook book, Position position)
    {
        var entries = new PolyglotEntry[Move.MaxLegalMoves];
        return entries[..book.WriteEntries(position, entries)];
    }

    private static IEnumerable<string> Describe(PolyglotBook book, Position position) =>
        EntriesAt(book, position).Select(entry => $"{entry.Move}/{entry.Weight}");

    private static Position At(params string[] moves)
    {
        var game = new Game();
        foreach (var move in moves)
        {
            game.MakeUciMove(move);
        }

        return game.Position;
    }

    private static Move Uci(Position position, string uci) =>
        position.TryParseUciMove(uci, out var move) ? move : throw new ArgumentException($"{uci} is not legal in {Fen.Format(position)}.", nameof(uci));
}
