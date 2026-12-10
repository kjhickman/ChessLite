using ChessLite.Movement;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Syzygy;

internal sealed class SyzygySearch(Dictionary<ulong, SyzygyTableSet> tables)
{
    private const int NoCapture = -3;

    private enum WdlProbe
    {
        Failed,
        Resolved,
        ResolvedByZeroingMove,
    }

    public static ReadOnlySpan<sbyte> DtzBeforeZeroing => [-1, -101, 0, 101, 1];

    public static bool IsMate(Game game) => game.IsInCheck() && !game.HasAnyLegalMove();

    public bool TryProbeWdl(Game game, out int wdl) => ProbeWdl(game, out wdl) != WdlProbe.Failed;

    public bool TryProbeDtz(Game game, out int dtz)
    {
        dtz = 0;
        var probe = ProbeWdl(game, out var wdl);
        if (probe == WdlProbe.Failed)
        {
            return false;
        }

        if (wdl == 0)
        {
            return true;
        }

        if (probe == WdlProbe.ResolvedByZeroingMove)
        {
            dtz = DtzBeforeZeroing[wdl + 2];
            return true;
        }

        Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var moveCount = 0;
        if (wdl > 0)
        {
            moveCount = game.WriteLegalMoves(moves);
            for (var i = 0; i < moveCount; i++)
            {
                var move = moves[i];
                if (!IsPawnMove(move) || move.IsCapture)
                {
                    continue;
                }

                game.MakeMoveUnchecked(move);
                var resolved = ProbeWdl(game, out var reply) != WdlProbe.Failed;
                game.UndoMove();
                if (!resolved)
                {
                    return false;
                }

                if (-reply == wdl)
                {
                    dtz = DtzBeforeZeroing[wdl + 2];
                    return true;
                }
            }
        }

        var lookup = ProbeDtzTable(game.Position, wdl, out var tableDtz);
        if (lookup == DtzLookup.Found)
        {
            dtz = DtzBeforeZeroing[wdl + 2] + (wdl > 0 ? tableDtz : -tableDtz);
            return true;
        }

        if (lookup != DtzLookup.OtherSideToMove)
        {
            return false;
        }

        int best;
        if (wdl > 0)
        {
            best = int.MaxValue;
        }
        else
        {
            best = DtzBeforeZeroing[wdl + 2];
            moveCount = game.WriteLegalMoves(moves);
        }

        for (var i = 0; i < moveCount; i++)
        {
            var move = moves[i];
            if (move.IsCapture || IsPawnMove(move))
            {
                continue;
            }

            game.MakeMoveUnchecked(move);
            var resolved = TryProbeDtz(game, out var reply);
            var value = -reply;
            var mates = resolved && value == 1 && IsMate(game);
            game.UndoMove();
            if (!resolved)
            {
                return false;
            }

            if (mates)
            {
                best = 1;
            }
            else if (wdl > 0)
            {
                if (value > 0 && value + 1 < best)
                {
                    best = value + 1;
                }
            }
            else if (value - 1 < best)
            {
                best = value - 1;
            }
        }

        dtz = best;
        return true;
    }

    private WdlProbe ProbeWdl(Game game, out int wdl)
    {
        wdl = 0;
        Span<Move> captures = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var captureCount = game.WriteLegalCaptures(captures);
        var bestCapture = NoCapture;
        var bestEnPassant = NoCapture;

        for (var i = 0; i < captureCount; i++)
        {
            var capture = captures[i];
            game.MakeMoveUnchecked(capture);
            var resolved = TryProbeCaptures(game, -2, -bestCapture, out var reply);
            game.UndoMove();
            if (!resolved)
            {
                return WdlProbe.Failed;
            }

            var value = -reply;
            if (value <= bestCapture)
            {
                continue;
            }

            if (value == 2)
            {
                wdl = 2;
                return WdlProbe.ResolvedByZeroingMove;
            }

            if (capture.SpecialMoveType != SpecialMoveType.EnPassant)
            {
                bestCapture = value;
            }
            else if (value > bestEnPassant)
            {
                bestEnPassant = value;
            }
        }

        if (!TryProbeWdlTable(game.Position, out var tableValue))
        {
            return WdlProbe.Failed;
        }

        if (bestEnPassant > bestCapture)
        {
            if (bestEnPassant > tableValue)
            {
                wdl = bestEnPassant;
                return WdlProbe.ResolvedByZeroingMove;
            }

            bestCapture = bestEnPassant;
        }

        if (bestCapture >= tableValue)
        {
            wdl = bestCapture;
            return bestCapture > 0 ? WdlProbe.ResolvedByZeroingMove : WdlProbe.Resolved;
        }

        if (bestEnPassant > NoCapture && tableValue == 0 && !game.IsInCheck() && OnlyEnPassantIsLegal(game))
        {
            wdl = bestEnPassant;
            return WdlProbe.ResolvedByZeroingMove;
        }

        wdl = tableValue;
        return WdlProbe.Resolved;
    }

    private bool TryProbeCaptures(Game game, int alpha, int beta, out int value)
    {
        value = 0;
        Span<Move> captures = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var captureCount = game.WriteLegalCaptures(captures);
        for (var i = 0; i < captureCount; i++)
        {
            game.MakeMoveUnchecked(captures[i]);
            var resolved = TryProbeCaptures(game, -beta, -alpha, out var reply);
            game.UndoMove();
            if (!resolved)
            {
                return false;
            }

            if (-reply > alpha)
            {
                if (-reply >= beta)
                {
                    value = -reply;
                    return true;
                }

                alpha = -reply;
            }
        }

        if (!TryProbeWdlTable(game.Position, out var tableValue))
        {
            return false;
        }

        value = Math.Max(alpha, tableValue);
        return true;
    }

    private bool TryProbeWdlTable(Position position, out int wdl)
    {
        var key = SyzygyMaterial.KeyOf(position);
        if (key == 0)
        {
            wdl = 0;
            return true;
        }

        wdl = 0;
        return tables.TryGetValue(key, out var tableSet) && tableSet.Wdl is { } table && table.TryProbe(position, key, out wdl);
    }

    private DtzLookup ProbeDtzTable(Position position, int wdl, out int dtz)
    {
        var key = SyzygyMaterial.KeyOf(position);
        if (tables.TryGetValue(key, out var tableSet) && tableSet.Dtz is { } table)
        {
            return table.Probe(position, key, wdl, out dtz);
        }

        dtz = 0;
        return DtzLookup.Missing;
    }

    private static bool OnlyEnPassantIsLegal(Game game)
    {
        Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var moveCount = game.WriteLegalMoves(moves);
        for (var i = 0; i < moveCount; i++)
        {
            if (moves[i].SpecialMoveType != SpecialMoveType.EnPassant)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsPawnMove(Move move) => move.PieceType is PieceType.WhitePawn or PieceType.BlackPawn;
}
