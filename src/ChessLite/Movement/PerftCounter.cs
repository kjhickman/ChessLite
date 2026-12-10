namespace ChessLite.Movement;

internal static class PerftCounter
{
    internal static long CountNodes(Game game, int depth)
    {
        if (depth == 0) return 1;

        Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var moveCount = game.WriteLegalMoves(moves);

        if (depth == 1) return moveCount;

        long nodes = 0;
        for (var i = 0; i < moveCount; i++)
        {
            game.MakeMoveUnchecked(moves[i]);
            nodes += CountNodes(game, depth - 1);
            game.UndoMove();
        }

        return nodes;
    }
}
