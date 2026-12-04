using System.Runtime.CompilerServices;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Movement;

internal static class MoveGeneration
{
    public const int MaxLegalMoves = 218; // Maximum legal moves in any chess position
    internal const int MaxPseudoLegalMoves = 256;

    /// <summary>
    /// Writes the legal moves of the side to move straight into <paramref name="moves"/>.
    /// Each piece's destinations are masked by the check-evasion mask and, for a pinned piece,
    /// by the line through the king and that piece, so no pseudo-legal move is ever produced.
    /// </summary>
    internal static int GenerateLegalMoves(Position position, Span<Move> moves)
    {
        return Generate(position, moves, capturesOnly: false);
    }

    /// <summary>
    /// Writes only the legal captures of the side to move, including en passant and capturing promotions.
    /// Every destination is masked to enemy pieces, so pushes, quiet promotions and castling never appear.
    /// </summary>
    internal static int GenerateLegalCaptures(Position position, Span<Move> moves)
    {
        return Generate(position, moves, capturesOnly: true);
    }

    private static int Generate(Position position, Span<Move> moves, bool capturesOnly)
    {
        var isWhite = position.WhiteToMove;
        var us = isWhite ? position.WhitePieces : position.BlackPieces;
        var them = isWhite ? position.BlackPieces : position.WhitePieces;
        var enemyKing = isWhite ? position.BlackKing : position.WhiteKing;
        var occupied = position.AllPieces;
        var kingSquare = (isWhite ? position.WhiteKing : position.BlackKing).GetFirstSquare();
        var checkers = ComputeCheckersAndPins(position, kingSquare, isWhite, out var pinned);
        var kingDanger = AttackGeneration.CalculateAttacksWithoutOpposingKing(position, forWhite: !isWhite);

        // A setup position may leave the enemy king attacked; it is never a capture target.
        var notOurs = ~(us | enemyKing);
        if (capturesOnly)
        {
            notOurs &= them;
        }

        var count = 0;

        if ((checkers & (checkers - 1)) != 0)
        {
            AddMoves(position, moves, ref count, kingSquare, AttackTables.KingAttacks[(int)kingSquare] & notOurs & ~kingDanger, them,
                isWhite ? PieceType.WhiteKing : PieceType.BlackKing);
            return count;
        }

        var targets = checkers.IsEmpty()
            ? notOurs
            : notOurs & (checkers | AttackTables.RayBetween[(int)kingSquare][(int)checkers.GetFirstSquare()]);

        GeneratePawnMoves(position, moves, ref count, isWhite, kingSquare, targets, pinned);

        var knights = (isWhite ? position.WhiteKnights : position.BlackKnights) & ~pinned;
        var knightType = isWhite ? PieceType.WhiteKnight : PieceType.BlackKnight;
        while (knights.IsNotEmpty())
        {
            var from = knights.GetFirstSquare();
            AddMoves(position, moves, ref count, from, AttackTables.KnightAttacks[(int)from] & targets, them, knightType);
            knights &= knights - 1;
        }

        var bishops = isWhite ? position.WhiteBishops : position.BlackBishops;
        var bishopType = isWhite ? PieceType.WhiteBishop : PieceType.BlackBishop;
        while (bishops.IsNotEmpty())
        {
            var from = bishops.GetFirstSquare();
            var destinations = MagicBitboards.GetBishopAttacks(from, occupied) & targets;
            AddMoves(position, moves, ref count, from, PinFilter(destinations, pinned, kingSquare, from), them, bishopType);
            bishops &= bishops - 1;
        }

        var rooks = isWhite ? position.WhiteRooks : position.BlackRooks;
        var rookType = isWhite ? PieceType.WhiteRook : PieceType.BlackRook;
        while (rooks.IsNotEmpty())
        {
            var from = rooks.GetFirstSquare();
            var destinations = MagicBitboards.GetRookAttacks(from, occupied) & targets;
            AddMoves(position, moves, ref count, from, PinFilter(destinations, pinned, kingSquare, from), them, rookType);
            rooks &= rooks - 1;
        }

        var queens = isWhite ? position.WhiteQueens : position.BlackQueens;
        var queenType = isWhite ? PieceType.WhiteQueen : PieceType.BlackQueen;
        while (queens.IsNotEmpty())
        {
            var from = queens.GetFirstSquare();
            var destinations = MagicBitboards.GetQueenAttacks(from, occupied) & targets;
            AddMoves(position, moves, ref count, from, PinFilter(destinations, pinned, kingSquare, from), them, queenType);
            queens &= queens - 1;
        }

        AddMoves(position, moves, ref count, kingSquare, AttackTables.KingAttacks[(int)kingSquare] & notOurs & ~kingDanger, them,
            isWhite ? PieceType.WhiteKing : PieceType.BlackKing);

        if (checkers.IsEmpty() && !capturesOnly)
        {
            GenerateCastling(position, moves, ref count, isWhite, kingSquare, occupied, kingDanger);
        }

        return count;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Bitboard PinFilter(Bitboard destinations, Bitboard pinned, Square kingSquare, Square from)
    {
        return pinned.Intersects(from)
            ? destinations & AttackTables.Line[(int)kingSquare * 64 + (int)from]
            : destinations;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AddMoves(Position position, Span<Move> moves, ref int count, Square from, Bitboard destinations, Bitboard them, PieceType pieceType)
    {
        var captures = destinations & them;
        while (captures.IsNotEmpty())
        {
            var to = captures.GetFirstSquare();
            moves[count++] = Move.CreateCapture(from, to, pieceType, position.Mailbox[(int)to]);
            captures &= captures - 1;
        }

        var quiets = destinations & ~them;
        while (quiets.IsNotEmpty())
        {
            var to = quiets.GetFirstSquare();
            moves[count++] = Move.CreateQuiet(from, to, pieceType);
            quiets &= quiets - 1;
        }
    }

    private static void GeneratePawnMoves(
        Position position,
        Span<Move> moves,
        ref int count,
        bool isWhite,
        Square kingSquare,
        Bitboard targets,
        Bitboard pinned)
    {
        var pawns = isWhite ? position.WhitePawns : position.BlackPawns;
        AddPawnMoves(position, moves, ref count, isWhite, pawns & ~pinned, targets);

        var pinnedPawns = pawns & pinned;
        while (pinnedPawns.IsNotEmpty())
        {
            var from = pinnedPawns.GetFirstSquare();
            AddPawnMoves(position, moves, ref count, isWhite, Bitboard.Mask(from), targets & AttackTables.Line[(int)kingSquare * 64 + (int)from]);
            pinnedPawns &= pinnedPawns - 1;
        }

        var enPassantTarget = position.LegalEnPassantTarget;
        if (enPassantTarget == Square.None)
        {
            return;
        }

        var candidates = (isWhite ? AttackTables.BlackPawnAttacks : AttackTables.WhitePawnAttacks)[(int)enPassantTarget]
            & (isWhite ? position.WhitePawns : position.BlackPawns);
        while (candidates.IsNotEmpty())
        {
            var from = candidates.GetFirstSquare();
            if (IsEnPassantLegal(position, isWhite, kingSquare, from, enPassantTarget))
            {
                moves[count++] = Move.CreateEnPassant(from, enPassantTarget, isWhite);
            }

            candidates &= candidates - 1;
        }
    }

    private const ulong Rank1 = 0xFFUL;
    private const ulong Rank4 = 0xFF000000UL;
    private const ulong Rank5 = 0xFF00000000UL;
    private const ulong Rank8 = 0xFF00000000000000UL;

    /// <summary>
    /// Generates pushes and captures for a set of pawns by shifting the whole set at once.
    /// Each destination set is split by the promotion rank; the origin is the destination minus the shift.
    /// </summary>
    private static void AddPawnMoves(Position position, Span<Move> moves, ref int count, bool isWhite, Bitboard pawns, Bitboard targets)
    {
        var pieceType = isWhite ? PieceType.WhitePawn : PieceType.BlackPawn;
        var them = isWhite ? position.BlackPieces : position.WhitePieces;
        var empty = ~position.AllPieces;
        var promotionRank = isWhite ? Rank8 : Rank1;

        Bitboard singlePushes = (isWhite ? pawns << 8 : pawns >> 8) & empty;
        Bitboard doublePushes = (isWhite ? singlePushes << 8 : singlePushes >> 8) & empty & (isWhite ? Rank4 : Rank5) & targets;
        singlePushes &= targets;
        var westPawns = pawns & ~Constants.FileA;
        var eastPawns = pawns & ~Constants.FileH;
        Bitboard westCaptures = (isWhite ? westPawns << 7 : westPawns >> 9) & them & targets;
        Bitboard eastCaptures = (isWhite ? eastPawns << 9 : eastPawns >> 7) & them & targets;

        var push = isWhite ? 8 : -8;
        var west = isWhite ? 7 : -9;
        var east = isWhite ? 9 : -7;

        var quiet = singlePushes & ~promotionRank;
        while (quiet.IsNotEmpty())
        {
            var to = quiet.GetFirstSquare();
            moves[count++] = Move.CreateQuiet(to - push, to, pieceType);
            quiet &= quiet - 1;
        }

        while (doublePushes.IsNotEmpty())
        {
            var to = doublePushes.GetFirstSquare();
            moves[count++] = Move.CreateDoublePawnPush(to - 2 * push, to, pieceType);
            doublePushes &= doublePushes - 1;
        }

        AddPawnCaptures(position, moves, ref count, westCaptures & ~promotionRank, west, pieceType);
        AddPawnCaptures(position, moves, ref count, eastCaptures & ~promotionRank, east, pieceType);

        if (((singlePushes | westCaptures | eastCaptures) & promotionRank).IsEmpty())
        {
            return;
        }

        var promotions = singlePushes & promotionRank;
        while (promotions.IsNotEmpty())
        {
            var to = promotions.GetFirstSquare();
            AddPromotions(moves, ref count, to - push, to, pieceType, PieceType.None);
            promotions &= promotions - 1;
        }

        AddPawnPromotionCaptures(position, moves, ref count, westCaptures & promotionRank, west, pieceType);
        AddPawnPromotionCaptures(position, moves, ref count, eastCaptures & promotionRank, east, pieceType);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AddPawnCaptures(Position position, Span<Move> moves, ref int count, Bitboard destinations, int offset, PieceType pieceType)
    {
        while (destinations.IsNotEmpty())
        {
            var to = destinations.GetFirstSquare();
            moves[count++] = Move.CreateCapture(to - offset, to, pieceType, position.Mailbox[(int)to]);
            destinations &= destinations - 1;
        }
    }

    private static void AddPawnPromotionCaptures(Position position, Span<Move> moves, ref int count, Bitboard destinations, int offset, PieceType pieceType)
    {
        while (destinations.IsNotEmpty())
        {
            var to = destinations.GetFirstSquare();
            AddPromotions(moves, ref count, to - offset, to, pieceType, position.Mailbox[(int)to]);
            destinations &= destinations - 1;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AddPromotions(Span<Move> moves, ref int count, Square from, Square to, PieceType pieceType, PieceType capturedPieceType)
    {
        if (capturedPieceType == PieceType.None)
        {
            moves[count++] = Move.CreatePromotion(from, to, pieceType, PromotedPieceType.Queen);
            moves[count++] = Move.CreatePromotion(from, to, pieceType, PromotedPieceType.Rook);
            moves[count++] = Move.CreatePromotion(from, to, pieceType, PromotedPieceType.Bishop);
            moves[count++] = Move.CreatePromotion(from, to, pieceType, PromotedPieceType.Knight);
            return;
        }

        moves[count++] = Move.CreatePromotion(from, to, pieceType, capturedPieceType, PromotedPieceType.Queen);
        moves[count++] = Move.CreatePromotion(from, to, pieceType, capturedPieceType, PromotedPieceType.Rook);
        moves[count++] = Move.CreatePromotion(from, to, pieceType, capturedPieceType, PromotedPieceType.Bishop);
        moves[count++] = Move.CreatePromotion(from, to, pieceType, capturedPieceType, PromotedPieceType.Knight);
    }

    /// <summary>
    /// Plays the en passant capture on the occupancy and tests whether the king is attacked afterwards.
    /// This covers pins along any line (including the rank both pawns leave) and whether the capture
    /// resolves a check. No other move may use the en passant square as a check evasion.
    /// </summary>
    private static bool IsEnPassantLegal(Position position, bool isWhite, Square kingSquare, Square from, Square to)
    {
        var capturedSquare = isWhite ? to - 8 : to + 8;
        var occupied = (position.AllPieces ^ Bitboard.Mask(from) ^ Bitboard.Mask(capturedSquare)) | Bitboard.Mask(to);
        var enemyPawns = (isWhite ? position.BlackPawns : position.WhitePawns).ClearSquare(capturedSquare);
        var enemyKnights = isWhite ? position.BlackKnights : position.WhiteKnights;
        var enemyBishopsQueens = isWhite ? position.BlackBishops | position.BlackQueens : position.WhiteBishops | position.WhiteQueens;
        var enemyRooksQueens = isWhite ? position.BlackRooks | position.BlackQueens : position.WhiteRooks | position.WhiteQueens;
        var pawnAttacks = isWhite ? AttackTables.WhitePawnAttacks : AttackTables.BlackPawnAttacks;

        return (pawnAttacks[(int)kingSquare] & enemyPawns).IsEmpty()
            && (AttackTables.KnightAttacks[(int)kingSquare] & enemyKnights).IsEmpty()
            && (MagicBitboards.GetBishopAttacks(kingSquare, occupied) & enemyBishopsQueens).IsEmpty()
            && (MagicBitboards.GetRookAttacks(kingSquare, occupied) & enemyRooksQueens).IsEmpty();
    }

    private static void GenerateCastling(
        Position position,
        Span<Move> moves,
        ref int count,
        bool isWhite,
        Square kingSquare,
        Bitboard occupied,
        Bitboard kingDanger)
    {
        if (isWhite)
        {
            if (kingSquare != Square.e1) return;

            if (position.CastlingRights.Contains(CastlingRights.WhiteKingside)
                && occupied.DoesNotIntersect(Constants.WhiteShortCastleEmptySquares)
                && kingDanger.DoesNotIntersect(Constants.F1Mask | Constants.G1Mask))
            {
                moves[count++] = Move.CreateShortCastle(true);
            }

            if (position.CastlingRights.Contains(CastlingRights.WhiteQueenside)
                && occupied.DoesNotIntersect(Constants.WhiteLongCastleEmptySquares)
                && kingDanger.DoesNotIntersect(Constants.D1Mask | Constants.C1Mask))
            {
                moves[count++] = Move.CreateLongCastle(true);
            }

            return;
        }

        if (kingSquare != Square.e8) return;

        if (position.CastlingRights.Contains(CastlingRights.BlackKingside)
            && occupied.DoesNotIntersect(Constants.BlackShortCastleEmptySquares)
            && kingDanger.DoesNotIntersect(Constants.F8Mask | Constants.G8Mask))
        {
            moves[count++] = Move.CreateShortCastle(false);
        }

        if (position.CastlingRights.Contains(CastlingRights.BlackQueenside)
            && occupied.DoesNotIntersect(Constants.BlackLongCastleEmptySquares)
            && kingDanger.DoesNotIntersect(Constants.D8Mask | Constants.C8Mask))
        {
            moves[count++] = Move.CreateLongCastle(false);
        }
    }

    /// <summary>
    /// Determines whether <paramref name="square"/> is attacked by the given side, from the attackers' point of view.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsSquareAttacked(Position position, Square square, bool byWhite)
    {
        var occupied = position.AllPieces;
        var pawnAttacks = byWhite ? AttackTables.BlackPawnAttacks : AttackTables.WhitePawnAttacks;
        return (pawnAttacks[(int)square] & (byWhite ? position.WhitePawns : position.BlackPawns)).IsNotEmpty()
            || (AttackTables.KnightAttacks[(int)square] & (byWhite ? position.WhiteKnights : position.BlackKnights)).IsNotEmpty()
            || (AttackTables.KingAttacks[(int)square] & (byWhite ? position.WhiteKing : position.BlackKing)).IsNotEmpty()
            || (MagicBitboards.GetBishopAttacks(square, occupied)
                & (byWhite ? position.WhiteBishops | position.WhiteQueens : position.BlackBishops | position.BlackQueens)).IsNotEmpty()
            || (MagicBitboards.GetRookAttacks(square, occupied)
                & (byWhite ? position.WhiteRooks | position.WhiteQueens : position.BlackRooks | position.BlackQueens)).IsNotEmpty();
    }

    /// <summary>
    /// Returns the pieces giving check and sets <paramref name="pinned"/> to the friendly pieces
    /// that are the only blocker between the king and an enemy slider.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Bitboard ComputeCheckersAndPins(Position position, Square kingSquare, bool isWhite, out Bitboard pinned)
    {
        var enemyPawns = isWhite ? position.BlackPawns : position.WhitePawns;
        var enemyKnights = isWhite ? position.BlackKnights : position.WhiteKnights;
        var enemyKing = isWhite ? position.BlackKing : position.WhiteKing;
        var enemyBishopsQueens = isWhite ? position.BlackBishops | position.BlackQueens : position.WhiteBishops | position.WhiteQueens;
        var enemyRooksQueens = isWhite ? position.BlackRooks | position.BlackQueens : position.WhiteRooks | position.WhiteQueens;
        var friendlyPieces = isWhite ? position.WhitePieces : position.BlackPieces;

        var checkers = ((isWhite ? AttackTables.WhitePawnAttacks : AttackTables.BlackPawnAttacks)[(int)kingSquare] & enemyPawns)
            | (AttackTables.KnightAttacks[(int)kingSquare] & enemyKnights)
            | (AttackTables.KingAttacks[(int)kingSquare] & enemyKing);

        var candidatePinners = (MagicBitboards.GetBishopAttacks(kingSquare, 0) & enemyBishopsQueens)
            | (MagicBitboards.GetRookAttacks(kingSquare, 0) & enemyRooksQueens);

        pinned = 0;
        while (candidatePinners.IsNotEmpty())
        {
            var pinnerSquare = candidatePinners.GetFirstSquare();
            var blockers = AttackTables.RayBetween[(int)kingSquare][(int)pinnerSquare] & position.AllPieces;
            if (blockers.IsEmpty())
            {
                checkers |= Bitboard.Mask(pinnerSquare);
            }
            else if ((blockers & (blockers - 1)).IsEmpty() && blockers.Intersects(friendlyPieces))
            {
                pinned |= blockers;
            }

            candidatePinners &= candidatePinners - 1;
        }

        return checkers;
    }
}
