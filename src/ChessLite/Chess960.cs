using System.Numerics;
using System.Runtime.CompilerServices;

namespace ChessLite;

/// <summary>
/// Creates the 960 start positions of Chess960, numbered 0 to 959 as Reinhard Scharnagl numbers their back ranks.
/// </summary>
/// <remarks>
/// <para>
/// Number 518 is the standard back rank <c>RNBQKBNR</c>, so <c>Chess960.CreatePosition(518)</c> equals
/// <c>new Position()</c>. Number 0 is <c>BBQNNRKR</c> and number 959 is <c>RKRNNQBB</c>.
/// </para>
/// <para>
/// Whether a position castles by Chess960 rules is answered by <see cref="Position.HasChess960CastlingRights"/>, not
/// by the number it started from: arrangement 518 castles exactly like standard chess.
/// </para>
/// </remarks>
public static class Chess960
{
    /// <summary>
    /// The number of Chess960 start positions. Valid numbers run from 0 to <c>PositionCount - 1</c>.
    /// </summary>
    public const int PositionCount = 960;

    private const int FileCount = 8;
    private const uint AllFiles = (1u << FileCount) - 1;

    private static ReadOnlySpan<byte> KnightPairs => [0, 1, 0, 2, 0, 3, 0, 4, 1, 2, 1, 3, 1, 4, 2, 3, 2, 4, 3, 4];

    /// <summary>
    /// Creates the Chess960 start position with back-rank arrangement <paramref name="number"/> for both sides.
    /// </summary>
    /// <param name="number">The Scharnagl number of the back rank, from 0 to 959.</param>
    /// <returns>
    /// A position with White's back rank in arrangement <paramref name="number"/>, Black's mirroring it, every pawn on
    /// its home square, White to move, every castling right with each right's rook on the rank, no en passant target,
    /// halfmove clock 0, and fullmove number 1.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="number"/> is outside 0 to 959.</exception>
    public static Position CreatePosition(int number)
    {
        ThrowIfOutOfRange(number);
        return CreatePosition(number, number);
    }

    /// <summary>
    /// Creates a Double Chess960 start position, where each side's back rank has its own arrangement.
    /// </summary>
    /// <param name="white">The Scharnagl number of White's back rank, from 0 to 959.</param>
    /// <param name="black">The Scharnagl number of the arrangement Black's back rank mirrors, from 0 to 959.</param>
    /// <returns>
    /// A position with every pawn on its home square, White to move, and every castling right. Each side's kingside
    /// right belongs to the rook on the h-file side of its king and its queenside right to the rook on the a-file
    /// side, for example <c>(h1, f1)</c> for White in arrangement 0 and <c>(c8, a8)</c> for Black in arrangement 959.
    /// </returns>
    /// <remarks>
    /// <see cref="Parsing.Fen.Format(Position)"/> writes the rights as <c>KQkq</c> because every castling rook is the
    /// outermost rook on its side, and <see cref="Parsing.Fen.Parse"/> of that text gives back an equal position.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="white"/> or <paramref name="black"/> is outside 0 to 959.
    /// </exception>
    public static Position CreatePosition(int white, int black)
    {
        ThrowIfOutOfRange(white);
        ThrowIfOutOfRange(black);
        Span<PieceKind> whiteBackRank = stackalloc PieceKind[FileCount];
        Span<PieceKind> blackBackRank = stackalloc PieceKind[FileCount];
        WriteBackRank(white, whiteBackRank);
        WriteBackRank(black, blackBackRank);
        return PositionSetup.CreateStart(whiteBackRank, blackBackRank).BuildUnchecked();
    }

    private static void ThrowIfOutOfRange(int number, [CallerArgumentExpression(nameof(number))] string? paramName = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(number, paramName);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(number, PositionCount, paramName);
    }

    private static void WriteBackRank(int number, Span<PieceKind> backRank)
    {
        var emptyFiles = AllFiles;
        Place(backRank, ref emptyFiles, 2 * (number % 4) + 1, PieceKind.Bishop);
        Place(backRank, ref emptyFiles, 2 * (number / 4 % 4), PieceKind.Bishop);
        PlaceOnEmptyFile(backRank, ref emptyFiles, number / 16 % 6, PieceKind.Queen);
        var knightPair = 2 * (number / 96);
        PlaceOnEmptyFile(backRank, ref emptyFiles, KnightPairs[knightPair + 1], PieceKind.Knight);
        PlaceOnEmptyFile(backRank, ref emptyFiles, KnightPairs[knightPair], PieceKind.Knight);
        PlaceOnEmptyFile(backRank, ref emptyFiles, 0, PieceKind.Rook);
        PlaceOnEmptyFile(backRank, ref emptyFiles, 0, PieceKind.King);
        PlaceOnEmptyFile(backRank, ref emptyFiles, 0, PieceKind.Rook);
    }

    private static void PlaceOnEmptyFile(Span<PieceKind> backRank, ref uint emptyFiles, int index, PieceKind kind)
    {
        var files = emptyFiles;
        for (var skipped = 0; skipped < index; skipped++)
        {
            files &= files - 1;
        }

        Place(backRank, ref emptyFiles, BitOperations.TrailingZeroCount(files), kind);
    }

    private static void Place(Span<PieceKind> backRank, ref uint emptyFiles, int file, PieceKind kind)
    {
        backRank[file] = kind;
        emptyFiles &= ~(1u << file);
    }
}
