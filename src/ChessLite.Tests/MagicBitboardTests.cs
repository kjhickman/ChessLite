using ChessLite.Movement;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class MagicBitboardTests
{
    private static readonly (int Rank, int File)[] RookDirections = [(1, 0), (-1, 0), (0, 1), (0, -1)];
    private static readonly (int Rank, int File)[] BishopDirections = [(1, 1), (1, -1), (-1, 1), (-1, -1)];

    [Test]
    public async Task GetRookAttacks_EveryBlockerSubsetOnEverySquare_MatchesRayWalk()
    {
        var mismatches = CountMismatches(RookDirections, MagicBitboards.GetRookAttacks);

        await Assert.That(mismatches).IsEqualTo(0);
    }

    [Test]
    public async Task GetBishopAttacks_EveryBlockerSubsetOnEverySquare_MatchesRayWalk()
    {
        var mismatches = CountMismatches(BishopDirections, MagicBitboards.GetBishopAttacks);

        await Assert.That(mismatches).IsEqualTo(0);
    }

    private static int CountMismatches((int Rank, int File)[] directions, Func<Square, Bitboard, Bitboard> lookup)
    {
        var mismatches = 0;

        for (var square = 0; square < 64; square++)
        {
            var rays = WalkRays(square, directions, 0);
            var blockers = 0UL;

            do
            {
                if (lookup((Square)square, blockers) != WalkRays(square, directions, blockers))
                {
                    mismatches++;
                }

                blockers = (blockers - rays) & rays;
            } while (blockers != 0);
        }

        return mismatches;
    }

    private static ulong WalkRays(int square, (int Rank, int File)[] directions, ulong blockers)
    {
        var attacks = 0UL;

        foreach (var (rankStep, fileStep) in directions)
        {
            var rank = square / 8 + rankStep;
            var file = square % 8 + fileStep;

            while (rank is >= 0 and < 8 && file is >= 0 and < 8)
            {
                var bit = 1UL << (rank * 8 + file);
                attacks |= bit;

                if ((blockers & bit) != 0)
                {
                    break;
                }

                rank += rankStep;
                file += fileStep;
            }
        }

        return attacks;
    }
}
