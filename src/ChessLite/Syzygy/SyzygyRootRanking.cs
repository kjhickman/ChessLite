using ChessLite.Movement;

namespace ChessLite.Syzygy;

internal static class SyzygyRootRanking
{
    private const int CertainWinRank = 100_000;
    private const int WinRankUnderRule50 = CertainWinRank - 100;

    public static bool TryRankByDtz(SyzygySearch search, Game game, ReadOnlySpan<Move> moves, bool hasRepeated, bool useRule50, Span<SyzygyRootMove> rootMoves)
    {
        var halfmoveClock = game.Position.HalfmoveClock;
        for (var i = 0; i < moves.Length; i++)
        {
            var resolved = true;
            int dtz;
            game.MakeMoveUnchecked(moves[i]);
            if (game.Position.HalfmoveClock == 0)
            {
                resolved = search.TryProbeWdl(game, out var reply);
                dtz = SyzygySearch.DtzBeforeZeroing[-reply + 2];
            }
            else if (game.IsSearchRepetition(1))
            {
                dtz = 0;
            }
            else
            {
                resolved = search.TryProbeDtz(game, out var reply);
                dtz = -reply;
                dtz += Math.Sign(dtz);
            }

            if (dtz == 2 && SyzygySearch.IsMate(game))
            {
                dtz = 1;
            }

            game.UndoMove();
            if (!resolved)
            {
                return false;
            }

            var rank = Rank(dtz, halfmoveClock, hasRepeated);
            rootMoves[i] = new SyzygyRootMove(moves[i], Classify(rank, useRule50), dtz, rank);
        }

        return true;
    }

    public static bool TryRankByWdl(SyzygySearch search, Game game, ReadOnlySpan<Move> moves, bool useRule50, Span<SyzygyRootMove> rootMoves)
    {
        for (var i = 0; i < moves.Length; i++)
        {
            var reply = 0;
            game.MakeMoveUnchecked(moves[i]);
            var isRuleDraw = useRule50 ? game.IsSearchDraw(1) : game.IsSearchRepetition(1);
            var resolved = isRuleDraw || search.TryProbeWdl(game, out reply);
            game.UndoMove();
            if (!resolved)
            {
                return false;
            }

            var rank = Rank(SyzygySearch.DtzBeforeZeroing[-reply + 2], halfmoveClock: 0, hasRepeated: false);
            rootMoves[i] = new SyzygyRootMove(moves[i], Classify(rank, useRule50), Dtz: null, rank);
        }

        return true;
    }

    private static int Rank(int dtz, int halfmoveClock, bool hasRepeated)
    {
        if (dtz > 0)
        {
            return dtz + halfmoveClock <= 99 && !hasRepeated ? CertainWinRank : CertainWinRank - (dtz + halfmoveClock);
        }

        if (dtz < 0)
        {
            return -dtz * 2 + halfmoveClock < 100 ? -CertainWinRank : -CertainWinRank + (-dtz + halfmoveClock);
        }

        return 0;
    }

    private static SyzygyWdl Classify(int rank, bool useRule50)
    {
        var winRank = useRule50 ? WinRankUnderRule50 : 1;
        return rank >= winRank ? SyzygyWdl.Win
            : rank > 0 ? SyzygyWdl.CursedWin
            : rank == 0 ? SyzygyWdl.Draw
            : rank > -winRank ? SyzygyWdl.BlessedLoss
            : SyzygyWdl.Loss;
    }
}
