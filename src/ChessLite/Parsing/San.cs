using ChessLite.Movement;
using ChessLite.State;

namespace ChessLite.Parsing;

/// <summary>
/// Provides methods to format Standard Algebraic Notation (SAN).
/// </summary>
public static class San
{
    /// <summary>
    /// Formats a single legal move in Standard Algebraic Notation (SAN).
    /// </summary>
    /// <param name="beforeMove">The position before the move is made.</param>
    /// <param name="move">The legal move to format.</param>
    /// <returns>The SAN text for <paramref name="move"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="move"/> is <see cref="Move.NullMove"/>.</exception>
    public static string Format(Position beforeMove, Move move)
    {
        if (move == Move.NullMove)
        {
            throw new ArgumentException("SAN cannot represent a null move.", nameof(move));
        }

        return SanWriter.Format(beforeMove, move);
    }

    /// <summary>
    /// Formats a line of legal moves as numbered Standard Algebraic Notation (SAN), such as <c>1. e4 e5 2. Nf3</c>.
    /// </summary>
    /// <param name="from">The position before the first move. It is left unchanged.</param>
    /// <param name="moves">
    /// The moves to format, played in order from <paramref name="from"/>. Each move must be legal in the position
    /// the moves before it lead to.
    /// </param>
    /// <returns>
    /// PGN movetext without comments or a result. A move number precedes each White move, and <c>N...</c> precedes
    /// the first move when Black moves first. Numbers start from <see cref="Position.FullmoveNumber"/>. Tokens are
    /// separated by single spaces, and moves carry check and mate suffixes as <see cref="Format"/> writes them.
    /// Returns <see cref="string.Empty"/> when <paramref name="moves"/> is empty.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="from"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="moves"/> contains <see cref="Move.NullMove"/>.</exception>
    public static string FormatLine(Position from, ReadOnlySpan<Move> moves)
    {
        ArgumentNullException.ThrowIfNull(from);
        if (moves.Contains(Move.NullMove))
        {
            throw new ArgumentException("SAN cannot represent a null move.", nameof(moves));
        }

        return SanWriter.FormatLine(from, moves);
    }
}
