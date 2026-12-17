namespace ChessLite;

/// <summary>
/// Counts the leaf nodes of the legal move tree, to check move generation against known counts.
/// </summary>
/// <remarks>
/// Both methods play and undo moves on the game they are given and return it in the state they found it, with the
/// same position and move history. They do not allocate unless the game's history has to grow to hold
/// <c>depth</c> more moves.
/// </remarks>
public static class Perft
{
    /// <summary>
    /// Counts the positions reached by every sequence of legal moves of the specified length.
    /// </summary>
    /// <param name="game">The game whose current position is the root. It is unchanged when the method returns.</param>
    /// <param name="depth">The number of plies to search. Depth 0 counts the root alone.</param>
    /// <returns>The number of leaf nodes, for example 4,865,609 for the starting position at depth 5.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="game"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="depth"/> is negative.</exception>
    public static long Count(Game game, int depth)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentOutOfRangeException.ThrowIfNegative(depth);

        return CountNodes(game, depth);
    }

    /// <summary>
    /// Counts the leaf nodes under each legal root move, to find which move a wrong <see cref="Count"/> comes from.
    /// </summary>
    /// <param name="game">The game whose current position is the root. It is unchanged when the method returns.</param>
    /// <param name="depth">The number of plies to search, counting the root move. Must be at least 1.</param>
    /// <param name="results">
    /// The span to write one entry per legal root move to, in the order <see cref="Position.WriteLegalMoves"/>
    /// writes them. It needs room for every legal root move, and <see cref="Move.MaxLegalMoves"/> entries always
    /// suffice.
    /// </param>
    /// <returns>
    /// The number of entries written. Their <c>Nodes</c> sum to <see cref="Count"/> for the same game and depth.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="game"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="depth"/> is less than 1.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="results"/> has no room for every legal root move. Nothing is written.
    /// </exception>
    public static int Divide(Game game, int depth, Span<(Move Move, long Nodes)> results)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentOutOfRangeException.ThrowIfLessThan(depth, 1);

        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        var moveCount = game.Position.WriteLegalMoves(moves);
        if (moveCount > results.Length)
        {
            throw new ArgumentException(
                "The span has no room for every legal root move. A span of Move.MaxLegalMoves entries always suffices.",
                nameof(results));
        }

        for (var i = 0; i < moveCount; i++)
        {
            game.MakeMoveUnchecked(moves[i]);
            results[i] = (moves[i], CountNodes(game, depth - 1));
            game.UndoMove();
        }

        return moveCount;
    }

    private static long CountNodes(Game game, int depth)
    {
        if (depth == 0) return 1;

        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        var moveCount = game.Position.WriteLegalMoves(moves);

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
