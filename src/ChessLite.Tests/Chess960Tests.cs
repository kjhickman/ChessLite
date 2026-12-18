using ChessLite.Parsing;

namespace ChessLite.Tests;

public class Chess960Tests
{
    private static readonly (int First, int Second)[] ScharnaglKnightPairs =
        [(0, 1), (0, 2), (0, 3), (0, 4), (1, 2), (1, 3), (1, 4), (2, 3), (2, 4), (3, 4)];

    [Test]
    [Arguments(0, "BBQNNRKR")]
    [Arguments(1, "BQNBNRKR")]
    [Arguments(2, "BQNNRBKR")]
    [Arguments(100, "QBBNRNKR")]
    [Arguments(357, "NRBBKRQN")]
    [Arguments(518, "RNBQKBNR")]
    [Arguments(534, "RNBKQBNR")]
    [Arguments(700, "RBQKNNBR")]
    [Arguments(959, "RKRNNQBB")]
    public async Task CreatePosition_ScharnaglNumber_PutsItsArrangementOnBothBackRanks(int number, string rank)
    {
        var position = Chess960.CreatePosition(number);

        await Assert.That(Fen.Format(position)).IsEqualTo($"{rank.ToLowerInvariant()}/pppppppp/8/8/8/8/PPPPPPPP/{rank} w KQkq - 0 1");
    }

    [Test]
    public async Task CreatePosition_518_EqualsTheStandardPosition()
    {
        var position = Chess960.CreatePosition(518);

        await Assert.That(position).IsEqualTo(new Position());
        await Assert.That(position.ZobristHash).IsEqualTo(new Position().ZobristHash);
    }

    [Test]
    public async Task CreatePosition_TwoNumbers_GivesEachSideItsOwnRankAndCastlingRooks()
    {
        var position = Chess960.CreatePosition(white: 0, black: 959);

        using (Assert.Multiple())
        {
            await Assert.That(Fen.Format(position)).IsEqualTo("rkrnnqbb/pppppppp/8/8/8/8/PPPPPPPP/BBQNNRKR w KQkq - 0 1");
            await Assert.That((position.WhiteKingsideRook, position.WhiteQueensideRook)).IsEqualTo((Square.h1, Square.f1));
            await Assert.That((position.BlackKingsideRook, position.BlackQueensideRook)).IsEqualTo((Square.c8, Square.a8));
        }
    }

    [Test]
    [Arguments(-1)]
    [Arguments(Chess960.PositionCount)]
    public async Task CreatePosition_NumberOutsideTheRange_ThrowsNamingIt(int number)
    {
        var single = Assert.Throws<ArgumentOutOfRangeException>(() => Chess960.CreatePosition(number));
        var white = Assert.Throws<ArgumentOutOfRangeException>(() => Chess960.CreatePosition(number, 0));
        var black = Assert.Throws<ArgumentOutOfRangeException>(() => Chess960.CreatePosition(0, number));

        using (Assert.Multiple())
        {
            await Assert.That(single.ParamName).IsEqualTo("number");
            await Assert.That(white.ParamName).IsEqualTo("white");
            await Assert.That(black.ParamName).IsEqualTo("black");
        }
    }

    [Test]
    public async Task CreatePosition_EveryNumber_EqualsTheShredderFenOfItsScharnaglRanks()
    {
        var mismatches = new List<int>();
        for (var number = 0; number < Chess960.PositionCount; number++)
        {
            var black = Chess960.PositionCount - 1 - number;
            var created = Chess960.CreatePosition(number, black);
            var parsed = Fen.Parse(ScharnaglFen(number, black));
            if (created != parsed
                || created.ZobristHash != parsed.ZobristHash
                || created.ToBuilder().Validate() != PositionValidationError.None
                || ChessLite.Perft.Count(new Game(created), 1) != ChessLite.Perft.Count(new Game(parsed), 1))
            {
                mismatches.Add(number);
            }
        }

        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task CreatePosition_EveryNumber_HasChess960CastlingRightsUnlessKingAndRooksStartOnStandardFiles()
    {
        var standardCastling = Enumerable.Range(0, Chess960.PositionCount)
            .Where(number => !Chess960.CreatePosition(number).HasChess960CastlingRights)
            .ToArray();
        var kingOnEAndRooksInCorners = Enumerable.Range(0, Chess960.PositionCount)
            .Where(number => ScharnaglRank(number) is ['R', _, _, _, 'K', _, _, 'R'])
            .ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(standardCastling).IsEquivalentTo(kingOnEAndRooksInCorners);
            await Assert.That(standardCastling.Length).IsEqualTo(18);
            await Assert.That(standardCastling).Contains(414).And.Contains(518);
        }
    }

    private static string ScharnaglFen(int white, int black)
    {
        var whiteRank = ScharnaglRank(white);
        var blackRank = ScharnaglRank(black);
        return $"{blackRank.ToLowerInvariant()}/pppppppp/8/8/8/8/PPPPPPPP/{whiteRank} w "
            + $"{ShredderRights(whiteRank)}{ShredderRights(blackRank).ToLowerInvariant()} - 0 1";
    }

    private static string ScharnaglRank(int number)
    {
        var rank = new char[8];
        rank[2 * (number % 4) + 1] = 'B';
        rank[2 * (number / 4 % 4)] = 'B';
        rank[EmptyFiles(rank)[number / 16 % 6]] = 'Q';
        var (first, second) = ScharnaglKnightPairs[number / 96];
        var forKnights = EmptyFiles(rank);
        (rank[forKnights[first]], rank[forKnights[second]]) = ('N', 'N');
        var last = EmptyFiles(rank);
        (rank[last[0]], rank[last[1]], rank[last[2]]) = ('R', 'K', 'R');
        return new string(rank);
    }

    private static int[] EmptyFiles(char[] rank) => [.. Enumerable.Range(0, rank.Length).Where(file => rank[file] == default)];

    private static string ShredderRights(string rank) => $"{(char)('A' + rank.LastIndexOf('R'))}{(char)('A' + rank.IndexOf('R'))}";
}
