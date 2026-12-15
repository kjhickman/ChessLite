using ChessLite.Movement;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Parsing;

/// <summary>
/// Provides methods to read positions in the form Polyglot opening books store them.
/// </summary>
/// <remarks>
/// Follows the Polyglot book format specification at <see href="https://hgm.nubati.net/book_format.html"/>.
/// </remarks>
public static partial class Polyglot
{
    private const int SquareCount = 64;
    private const int CastlingOffset = 768;
    private const int EnPassantOffset = 772;
    private const int WhiteToMoveOffset = 780;

    private static ReadOnlySpan<CastlingRights> CastlingOrder =>
    [
        CastlingRights.WhiteKingside,
        CastlingRights.WhiteQueenside,
        CastlingRights.BlackKingside,
        CastlingRights.BlackQueenside,
    ];

    /// <summary>
    /// Computes the Polyglot key of a position, the key a book stores the position's entries under.
    /// </summary>
    /// <param name="position">The position to compute the key of.</param>
    /// <returns>The Polyglot key, for example <c>0x463B96181691FC9C</c> for the initial position.</returns>
    /// <remarks>
    /// <para>
    /// Does not allocate. The key is unrelated to <see cref="Position.ZobristHash"/> and ignores the halfmove clock and
    /// fullmove number.
    /// </para>
    /// <para>
    /// The en passant file counts whenever a pawn of the side to move stands beside the pawn that was just pushed two
    /// squares, even if capturing en passant is illegal, for example because that pawn is pinned.
    /// </para>
    /// <para>
    /// Each castling right counts by color and side only, because the format defines no keys for rook files.
    /// In Chess960, a position where a right belongs to a rook that is not the outermost rook on its side gets the same
    /// key as the position where that right belongs to the outermost rook.
    /// </para>
    /// </remarks>
    public static ulong Key(Position position)
    {
        var random64 = Random64;
        ulong key = 0;
        for (var piece = PieceType.WhitePawn; piece <= PieceType.BlackKing; piece++)
        {
            var offset = SquareCount * KindOf(piece);
            var board = position.GetPieceBitboard(piece);
            while (board.IsNotEmpty())
            {
                key ^= random64[offset + (int)board.GetFirstSquare()];
                board &= board - 1;
            }
        }

        var castlingOrder = CastlingOrder;
        for (var i = 0; i < castlingOrder.Length; i++)
        {
            if (position.CastlingRights.Contains(castlingOrder[i]))
            {
                key ^= random64[CastlingOffset + i];
            }
        }

        var us = position.SideToMove;
        var enPassantTarget = position.EnPassantTarget;
        if (enPassantTarget != Square.None
            && AttackTables.GetPawnAttacks(enPassantTarget, us.Opponent()).Intersects(position.Pieces(us, PieceKind.Pawn)))
        {
            key ^= random64[EnPassantOffset + enPassantTarget.GetFile()];
        }

        if (us == PlayerColor.White)
        {
            key ^= random64[WhiteToMoveOffset];
        }

        return key;
    }

    private static int KindOf(PieceType piece) =>
        piece.IsWhite()
            ? 2 * (piece - PieceType.WhitePawn) + 1
            : 2 * (piece - PieceType.BlackPawn);
}
