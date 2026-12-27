namespace ChessLite.Parsing;

/// <summary>
/// Provides methods to read positions and moves in the form Polyglot opening books store them.
/// </summary>
/// <remarks>
/// Follows the Polyglot book format specification at <see href="https://hgm.nubati.net/book_format.html"/>.
/// </remarks>
public static partial class Polyglot
{
    internal const int EntrySize = 16;

    private const int SquareCount = 64;
    private const int CastlingOffset = 768;
    private const int EnPassantOffset = 772;
    private const int WhiteToMoveOffset = 780;
    private const int SquareMask = 63;
    private const int FromShift = 6;
    private const int PromotionShift = 12;
    private const int QueenPromotionCode = 4;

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
            if (position.CastlingRights.ContainsAny(castlingOrder[i]))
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

    /// <summary>
    /// Decodes a move stored in a Polyglot book entry into the legal move it names in a position.
    /// </summary>
    /// <param name="position">The position the book entry belongs to.</param>
    /// <param name="bookMove">The 16-bit move field of the entry, already read as big-endian.</param>
    /// <param name="move">
    /// The matching legal move, equal to the one produced by <see cref="Position.WriteLegalMoves(Span{Move})"/>,
    /// or <see cref="Move.NullMove"/> if <paramref name="bookMove"/> is malformed or names no legal move in
    /// <paramref name="position"/>.
    /// </param>
    /// <returns><see langword="true"/> if a matching legal move was found. Otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// <para>
    /// Does not allocate and does not throw.
    /// </para>
    /// <para>
    /// The format stores a castle as the king moving onto its castling rook's square, for example <c>e1h1</c> for an
    /// orthodox kingside castle or <c>b1a1</c> for a Chess960 king on b1 castling with the rook on a1, as
    /// <see cref="Uci.Format(Move, bool)"/> writes it in Chess960 form. A castle stored as the king's destination, such as
    /// <c>e1g1</c> with the rook on h1, matches too when the king moves at least two squares. A castle that moves the king
    /// one square or none matches only as the king moving onto the rook's square.
    /// </para>
    /// <para>
    /// A move with bit 15 set or a promotion field above 4 does not match.
    /// </para>
    /// </remarks>
    public static bool TryDecodeMove(Position position, ushort bookMove, out Move move)
    {
        var promotionCode = bookMove >> PromotionShift;
        if (promotionCode > QueenPromotionCode)
        {
            move = Move.NullMove;
            return false;
        }

        var to = (Square)(bookMove & SquareMask);
        var from = (Square)((bookMove >> FromShift) & SquareMask);
        var promotion = promotionCode == 0 ? PromotedPieceType.None : (PromotedPieceType)(promotionCode + 1);
        return MoveGeneration.TryGetLegalMoveWithRookCastle(position, from, to, promotion, out move)
            || position.TryGetLegalMove(from, to, promotion, out move);
    }

    internal static ushort EncodeMove(Move move)
    {
        var to = move.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle
            ? move.GetCastlingRookSquares().From
            : move.To;
        var promotionCode = move.PromotedPieceType == PromotedPieceType.None ? 0 : (int)move.PromotedPieceType - 1;
        return (ushort)(promotionCode << PromotionShift | (int)move.From << FromShift | (int)to);
    }

    private static int KindOf(PieceType piece) =>
        piece.IsWhite()
            ? 2 * (piece - PieceType.WhitePawn) + 1
            : 2 * (piece - PieceType.BlackPawn);
}
