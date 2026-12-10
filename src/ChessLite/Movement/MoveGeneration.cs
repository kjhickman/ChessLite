using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Movement;

internal static class MoveGeneration
{
    public const int MaxLegalMoves = 218;
    internal const int MaxPseudoLegalMoves = 256;

    [Flags]
    private enum MoveSelection : byte
    {
        Captures = 1,
        QuietPromotions = 2,
        Quiets = 4,
        Tactical = Captures | QuietPromotions,
        All = Captures | QuietPromotions | Quiets,
    }

    /// <summary>
    /// Writes the legal moves of the side to move straight into <paramref name="moves"/>.
    /// Each piece's destinations are masked by the check-evasion mask and, for a pinned piece,
    /// by the line through the king and that piece, so no pseudo-legal move is ever produced.
    /// </summary>
    internal static int GenerateLegalMoves(Position position, Span<Move> moves)
    {
        return Generate(position, moves, MoveSelection.All);
    }

    /// <summary>
    /// Writes only the legal captures of the side to move, including en passant and capturing promotions.
    /// Every destination is masked to enemy pieces, so pushes, quiet promotions and castling never appear.
    /// </summary>
    internal static int GenerateLegalCaptures(Position position, Span<Move> moves)
    {
        return Generate(position, moves, MoveSelection.Captures);
    }

    internal static int GenerateLegalTacticalMoves(Position position, Span<Move> moves)
    {
        return Generate(position, moves, MoveSelection.Tactical);
    }

    internal static int GenerateLegalQuietMoves(Position position, Span<Move> moves)
    {
        return Generate(position, moves, MoveSelection.Quiets);
    }

    private static int Generate(Position position, Span<Move> moves, MoveSelection selection)
    {
        var isWhite = position.WhiteToMove;
        var them = isWhite ? position.BlackPieces : position.WhitePieces;
        var enemyKing = isWhite ? position.BlackKing : position.WhiteKing;
        var occupied = position.AllPieces;
        var empty = ~occupied;
        var kingSquare = (isWhite ? position.WhiteKing : position.BlackKing).GetFirstSquare();
        var checkers = ComputeCheckersAndPins(position, kingSquare, isWhite, out var pinned);
        var kingDanger = AttackGeneration.CalculateAttacksWithoutOpposingKing(position, forWhite: !isWhite);
        var promotionRank = isWhite ? Rank8 : Rank1;

        // A setup position may leave the enemy king attacked; it is never a capture target.
        Bitboard captureSquares = (selection & MoveSelection.Captures) != 0 ? them & ~enemyKing : 0;
        Bitboard quietSquares = (selection & MoveSelection.Quiets) != 0 ? empty : 0;
        Bitboard quietPromotionSquares = (selection & MoveSelection.QuietPromotions) != 0 ? empty & promotionRank : 0;
        var pieceSquares = captureSquares | quietSquares;
        var pawnSquares = captureSquares | (quietSquares & ~promotionRank) | quietPromotionSquares;

        if ((checkers & (checkers - 1)) != 0)
        {
            return AddMoves(position, moves, 0, kingSquare, AttackTables.KingAttacks[(int)kingSquare] & pieceSquares & ~kingDanger, them,
                isWhite ? PieceType.WhiteKing : PieceType.BlackKing);
        }

        Bitboard evasion = checkers.IsEmpty()
            ? ulong.MaxValue
            : checkers | AttackTables.RayBetween[(int)kingSquare][(int)checkers.GetFirstSquare()];
        var pieceTargets = pieceSquares & evasion;
        var pawnTargets = pawnSquares & evasion;

        var count = GeneratePawnMoves(position, moves, 0, isWhite, kingSquare, pawnTargets, pinned,
            includeEnPassant: (selection & MoveSelection.Captures) != 0);

        var knights = (isWhite ? position.WhiteKnights : position.BlackKnights) & ~pinned;
        var knightType = isWhite ? PieceType.WhiteKnight : PieceType.BlackKnight;
        while (knights.IsNotEmpty())
        {
            var from = knights.GetFirstSquare();
            count = AddMoves(position, moves, count, from, AttackTables.KnightAttacks[(int)from] & pieceTargets, them, knightType);
            knights &= knights - 1;
        }

        var bishops = isWhite ? position.WhiteBishops : position.BlackBishops;
        var bishopType = isWhite ? PieceType.WhiteBishop : PieceType.BlackBishop;
        while (bishops.IsNotEmpty())
        {
            var from = bishops.GetFirstSquare();
            var destinations = MagicBitboards.GetBishopAttacks(from, occupied) & pieceTargets;
            count = AddMoves(position, moves, count, from, PinFilter(destinations, pinned, kingSquare, from), them, bishopType);
            bishops &= bishops - 1;
        }

        var rooks = isWhite ? position.WhiteRooks : position.BlackRooks;
        var rookType = isWhite ? PieceType.WhiteRook : PieceType.BlackRook;
        while (rooks.IsNotEmpty())
        {
            var from = rooks.GetFirstSquare();
            var destinations = MagicBitboards.GetRookAttacks(from, occupied) & pieceTargets;
            count = AddMoves(position, moves, count, from, PinFilter(destinations, pinned, kingSquare, from), them, rookType);
            rooks &= rooks - 1;
        }

        var queens = isWhite ? position.WhiteQueens : position.BlackQueens;
        var queenType = isWhite ? PieceType.WhiteQueen : PieceType.BlackQueen;
        while (queens.IsNotEmpty())
        {
            var from = queens.GetFirstSquare();
            var destinations = MagicBitboards.GetQueenAttacks(from, occupied) & pieceTargets;
            count = AddMoves(position, moves, count, from, PinFilter(destinations, pinned, kingSquare, from), them, queenType);
            queens &= queens - 1;
        }

        count = AddMoves(position, moves, count, kingSquare, AttackTables.KingAttacks[(int)kingSquare] & pieceSquares & ~kingDanger, them,
            isWhite ? PieceType.WhiteKing : PieceType.BlackKing);

        if (checkers.IsEmpty() && (selection & MoveSelection.Quiets) != 0 && HoldsCastlingRight(position, isWhite))
        {
            count = GenerateCastling(position, moves, count, isWhite, occupied, kingDanger);
        }

        return count;
    }

    internal static bool HasLegalMove(Position position)
    {
        var isWhite = position.WhiteToMove;
        var us = isWhite ? position.WhitePieces : position.BlackPieces;
        var enemyKing = isWhite ? position.BlackKing : position.WhiteKing;
        var occupied = position.AllPieces;
        var kingSquare = (isWhite ? position.WhiteKing : position.BlackKing).GetFirstSquare();
        var checkers = ComputeCheckersAndPins(position, kingSquare, isWhite, out var pinned);
        var kingDanger = AttackGeneration.CalculateAttacksWithoutOpposingKing(position, forWhite: !isWhite);
        var notOurs = ~(us | enemyKing);

        if ((AttackTables.KingAttacks[(int)kingSquare] & notOurs & ~kingDanger).IsNotEmpty())
        {
            return true;
        }

        if ((checkers & (checkers - 1)) != 0)
        {
            return false;
        }

        var targets = checkers.IsEmpty()
            ? notOurs
            : notOurs & (checkers | AttackTables.RayBetween[(int)kingSquare][(int)checkers.GetFirstSquare()]);

        if (HasPawnMove(position, isWhite, kingSquare, targets, pinned) || HasEnPassantMove(position, isWhite, kingSquare))
        {
            return true;
        }

        var unpinned = ~pinned;
        var knights = isWhite ? position.WhiteKnights : position.BlackKnights;
        var bishops = isWhite ? position.WhiteBishops : position.BlackBishops;
        var rooks = isWhite ? position.WhiteRooks : position.BlackRooks;
        var queens = isWhite ? position.WhiteQueens : position.BlackQueens;

        var unpinnedDestinations = AttackGeneration.CalculateKnightAttacks(knights & unpinned)
            | AttackGeneration.CalculateBishopAttacks(bishops & unpinned, occupied)
            | AttackGeneration.CalculateRookAttacks(rooks & unpinned, occupied)
            | AttackGeneration.CalculateQueenAttacks(queens & unpinned, occupied);
        if ((unpinnedDestinations & targets).IsNotEmpty())
        {
            return true;
        }

        var pinnedSliders = (bishops | rooks | queens) & pinned;
        while (pinnedSliders.IsNotEmpty())
        {
            var from = pinnedSliders.GetFirstSquare();
            var attacks = bishops.Intersects(from) ? MagicBitboards.GetBishopAttacks(from, occupied)
                : rooks.Intersects(from) ? MagicBitboards.GetRookAttacks(from, occupied)
                : MagicBitboards.GetQueenAttacks(from, occupied);
            if (PinFilter(attacks & targets, pinned, kingSquare, from).IsNotEmpty())
            {
                return true;
            }

            pinnedSliders &= pinnedSliders - 1;
        }

        if (checkers.IsNotEmpty())
        {
            return false;
        }

        Span<Move> castling = stackalloc Move[2];
        return GenerateCastling(position, castling, 0, isWhite, occupied, kingDanger) > 0;
    }

    internal static bool TryGetLegalMove(Position position, Square from, Square to, PromotedPieceType promotion, out Move move)
    {
        move = Move.NullMove;
        if (!from.IsValid() || !to.IsValid())
        {
            return false;
        }

        var isWhite = position.WhiteToMove;
        var piece = position.Mailbox[(int)from];
        if (!IsOwnPiece(piece, isWhite))
        {
            return false;
        }

        if (piece is PieceType.WhiteKing or PieceType.BlackKing)
        {
            return TryGetKingMove(position, isWhite, from, to, promotion, out move);
        }

        var captured = position.Mailbox[(int)to];
        if (IsOwnPiece(captured, isWhite) || captured == (isWhite ? PieceType.BlackKing : PieceType.WhiteKing))
        {
            return false;
        }

        var kingSquare = (isWhite ? position.WhiteKing : position.BlackKing).GetFirstSquare();
        return piece is PieceType.WhitePawn or PieceType.BlackPawn
            ? TryGetPawnMove(position, isWhite, kingSquare, from, to, promotion, out move)
            : TryGetPieceMove(position, isWhite, kingSquare, from, to, promotion, out move);
    }

    private static bool TryGetPawnMove(
        Position position,
        bool isWhite,
        Square kingSquare,
        Square from,
        Square to,
        PromotedPieceType promotion,
        out Move move)
    {
        var piece = isWhite ? PieceType.WhitePawn : PieceType.BlackPawn;
        var captured = position.Mailbox[(int)to];
        var forward = isWhite ? 8 : -8;
        var delta = (int)to - (int)from;
        move = Move.NullMove;

        if (captured == PieceType.None && delta == 2 * forward)
        {
            if (from.GetRank() != (isWhite ? 1 : 6)
                || promotion != PromotedPieceType.None
                || position.Mailbox[(int)from + forward] != PieceType.None)
            {
                return false;
            }

            move = Move.CreateDoublePawnPush(from, to, piece);
        }
        else if (captured == PieceType.None && delta == forward)
        {
            if (!HasValidPromotion(to, isWhite, promotion))
            {
                return false;
            }

            move = CreateStandardMove(from, to, piece, PieceType.None, promotion);
        }
        else if (!AttackTables.GetPawnAttacks(from, isWhite).Intersects(to))
        {
            return false;
        }
        else if (captured == PieceType.None)
        {
            if (to != position.LegalEnPassantTarget
                || promotion != PromotedPieceType.None
                || !IsEnPassantLegal(position, isWhite, kingSquare, from, to))
            {
                return false;
            }

            move = Move.CreateEnPassant(from, to, isWhite);
            return true;
        }
        else
        {
            if (!HasValidPromotion(to, isWhite, promotion))
            {
                return false;
            }

            move = CreateStandardMove(from, to, piece, captured, promotion);
        }

        if (IsKingAttackedAfterMove(position, isWhite, kingSquare, from, to, Bitboard.Mask(to)))
        {
            move = Move.NullMove;
            return false;
        }

        return true;
    }

    private static bool TryGetKingMove(
        Position position,
        bool isWhite,
        Square from,
        Square to,
        PromotedPieceType promotion,
        out Move move)
    {
        move = Move.NullMove;
        if (promotion != PromotedPieceType.None)
        {
            return false;
        }

        var captured = position.Mailbox[(int)to];
        if (!AttackTables.KingAttacks[(int)from].Intersects(to) || IsOwnPiece(captured, isWhite))
        {
            return TryGetCastlingMove(position, isWhite, from, to, out move);
        }

        if (captured == (isWhite ? PieceType.BlackKing : PieceType.WhiteKing)
            || IsKingAttackedAfterMove(position, isWhite, to, from, to, Bitboard.Mask(to)))
        {
            return false;
        }

        var piece = isWhite ? PieceType.WhiteKing : PieceType.BlackKing;
        move = CreateStandardMove(from, to, piece, captured, PromotedPieceType.None);
        return true;
    }

    private static bool TryGetPieceMove(
        Position position,
        bool isWhite,
        Square kingSquare,
        Square from,
        Square to,
        PromotedPieceType promotion,
        out Move move)
    {
        move = Move.NullMove;
        var piece = position.Mailbox[(int)from];
        if (promotion != PromotedPieceType.None
            || !GetPieceAttacks(piece, from, position.AllPieces).Intersects(to)
            || IsKingAttackedAfterMove(position, isWhite, kingSquare, from, to, Bitboard.Mask(to)))
        {
            return false;
        }

        move = CreateStandardMove(from, to, piece, position.Mailbox[(int)to], PromotedPieceType.None);
        return true;
    }

    private static bool TryGetCastlingMove(Position position, bool isWhite, Square from, Square to, out Move move)
    {
        Span<Move> castles = stackalloc Move[2];
        var count = GenerateCastling(position, isWhite, castles);
        for (var i = 0; i < count; i++)
        {
            var castle = castles[i];
            if (castle.From == from && castle.To == to && !castle.IsCastleAmbiguousBySquares)
            {
                move = castle;
                return true;
            }
        }

        move = Move.NullMove;
        return false;
    }

    internal static bool TryGetLegalCastle(Position position, Move castle, out Move legalCastle)
    {
        Span<Move> castles = stackalloc Move[2];
        var count = GenerateCastling(position, position.WhiteToMove, castles);
        for (var i = 0; i < count; i++)
        {
            var candidate = castles[i];
            if (candidate.From == castle.From && candidate.To == castle.To && candidate.SpecialMoveType == castle.SpecialMoveType)
            {
                legalCastle = candidate;
                return true;
            }
        }

        legalCastle = Move.NullMove;
        return false;
    }

    internal static bool TryGetLegalCastleWithRook(Position position, Square kingFrom, Square rookFrom, out Move legalCastle)
    {
        Span<Move> castles = stackalloc Move[2];
        var count = GenerateCastling(position, position.WhiteToMove, castles);
        for (var i = 0; i < count; i++)
        {
            var candidate = castles[i];
            if (candidate.From == kingFrom && candidate.GetCastlingRookSquares().From == rookFrom)
            {
                legalCastle = candidate;
                return true;
            }
        }

        legalCastle = Move.NullMove;
        return false;
    }

    private static int GenerateCastling(Position position, bool isWhite, Span<Move> castles)
    {
        if (!HoldsCastlingRight(position, isWhite))
        {
            return 0;
        }

        return GenerateCastling(position, castles, 0, isWhite, position.AllPieces,
            AttackGeneration.CalculateAttacksWithoutOpposingKing(position, forWhite: !isWhite));
    }

    private static bool IsKingAttackedAfterMove(Position position, bool isWhite, Square kingSquare, Square from, Square to, Bitboard captured)
    {
        var occupied = (position.AllPieces & ~Bitboard.Mask(from) & ~captured) | Bitboard.Mask(to);
        return IsSquareAttackedByEnemy(position, isWhite, kingSquare, occupied, captured);
    }

    private static bool IsSquareAttackedByEnemy(Position position, bool isWhite, Square square, Bitboard occupied, Bitboard removed)
    {
        var enemyPawns = (isWhite ? position.BlackPawns : position.WhitePawns) & ~removed;
        var enemyKnights = (isWhite ? position.BlackKnights : position.WhiteKnights) & ~removed;
        var enemyKing = isWhite ? position.BlackKing : position.WhiteKing;
        var enemyBishopsQueens = (isWhite ? position.BlackBishops | position.BlackQueens : position.WhiteBishops | position.WhiteQueens) & ~removed;
        var enemyRooksQueens = (isWhite ? position.BlackRooks | position.BlackQueens : position.WhiteRooks | position.WhiteQueens) & ~removed;

        return ((isWhite ? AttackTables.WhitePawnAttacks : AttackTables.BlackPawnAttacks)[(int)square] & enemyPawns).IsNotEmpty()
            || (AttackTables.KnightAttacks[(int)square] & enemyKnights).IsNotEmpty()
            || (AttackTables.KingAttacks[(int)square] & enemyKing).IsNotEmpty()
            || (MagicBitboards.GetBishopAttacks(square, occupied) & enemyBishopsQueens).IsNotEmpty()
            || (MagicBitboards.GetRookAttacks(square, occupied) & enemyRooksQueens).IsNotEmpty();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsOwnPiece(PieceType piece, bool isWhite)
    {
        return piece != PieceType.None && piece.IsWhite() == isWhite;
    }

    private static bool HasValidPromotion(Square to, bool isWhite, PromotedPieceType promotion)
    {
        if (to.GetRank() != (isWhite ? 7 : 0))
        {
            return promotion == PromotedPieceType.None;
        }

        return promotion is PromotedPieceType.Knight or PromotedPieceType.Bishop or PromotedPieceType.Rook or PromotedPieceType.Queen;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Move CreateStandardMove(Square from, Square to, PieceType piece, PieceType captured, PromotedPieceType promotion)
    {
        if (promotion == PromotedPieceType.None)
        {
            return captured == PieceType.None
                ? Move.CreateQuiet(from, to, piece)
                : Move.CreateCapture(from, to, piece, captured);
        }

        return captured == PieceType.None
            ? Move.CreatePromotion(from, to, piece, promotion)
            : Move.CreatePromotion(from, to, piece, captured, promotion);
    }

    private static Bitboard GetPieceAttacks(PieceType piece, Square from, Bitboard occupied)
    {
        return piece switch
        {
            PieceType.WhiteKnight or PieceType.BlackKnight => AttackTables.KnightAttacks[(int)from],
            PieceType.WhiteBishop or PieceType.BlackBishop => MagicBitboards.GetBishopAttacks(from, occupied),
            PieceType.WhiteRook or PieceType.BlackRook => MagicBitboards.GetRookAttacks(from, occupied),
            PieceType.WhiteQueen or PieceType.BlackQueen => MagicBitboards.GetQueenAttacks(from, occupied),
            _ => default,
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Bitboard PinFilter(Bitboard destinations, Bitboard pinned, Square kingSquare, Square from)
    {
        return pinned.Intersects(from)
            ? destinations & AttackTables.Line[(int)kingSquare * 64 + (int)from]
            : destinations;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static PieceType PieceOn(ref PieceType mailbox, Square square)
    {
        return Unsafe.Add(ref mailbox, (int)square & 63);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int AddMoves(Position position, Span<Move> moves, int count, Square from, Bitboard destinations, Bitboard them, PieceType pieceType)
    {
        if (destinations.IsEmpty())
        {
            return count;
        }

        var batch = MoveBatch.Reserve(moves, count, destinations);
        var captures = destinations & them;
        if (captures.IsNotEmpty())
        {
            ref var mailbox = ref MemoryMarshal.GetArrayDataReference(position.Mailbox);
            do
            {
                var to = captures.GetFirstSquare();
                batch.Add(Move.CreateCapture(from, to, pieceType, PieceOn(ref mailbox, to)));
                captures &= captures - 1;
            }
            while (captures.IsNotEmpty());
        }

        var quiets = destinations & ~them;
        while (quiets.IsNotEmpty())
        {
            var to = quiets.GetFirstSquare();
            batch.Add(Move.CreateQuiet(from, to, pieceType));
            quiets &= quiets - 1;
        }

        return batch.Count;
    }

    private static int GeneratePawnMoves(
        Position position,
        Span<Move> moves,
        int count,
        bool isWhite,
        Square kingSquare,
        Bitboard targets,
        Bitboard pinned,
        bool includeEnPassant)
    {
        var pawns = isWhite ? position.WhitePawns : position.BlackPawns;
        count = AddPawnMoves(position, moves, count, isWhite, pawns & ~pinned, targets);

        var pinnedPawns = pawns & pinned;
        while (pinnedPawns.IsNotEmpty())
        {
            var from = pinnedPawns.GetFirstSquare();
            count = AddPawnMoves(position, moves, count, isWhite, Bitboard.Mask(from), targets & AttackTables.Line[(int)kingSquare * 64 + (int)from]);
            pinnedPawns &= pinnedPawns - 1;
        }

        var enPassantTarget = position.LegalEnPassantTarget;
        if (!includeEnPassant || enPassantTarget == Square.None)
        {
            return count;
        }

        var candidates = (isWhite ? AttackTables.BlackPawnAttacks : AttackTables.WhitePawnAttacks)[(int)enPassantTarget]
            & (isWhite ? position.WhitePawns : position.BlackPawns);
        while (candidates.IsNotEmpty())
        {
            var from = candidates.GetFirstSquare();
            if (IsEnPassantLegal(position, isWhite, kingSquare, from, enPassantTarget))
            {
                count = MoveBatch.Write(moves, count, Move.CreateEnPassant(from, enPassantTarget, isWhite));
            }

            candidates &= candidates - 1;
        }

        return count;
    }

    private static bool HasPawnMove(Position position, bool isWhite, Square kingSquare, Bitboard targets, Bitboard pinned)
    {
        var pawns = isWhite ? position.WhitePawns : position.BlackPawns;
        if (HasPawnDestination(position, isWhite, pawns & ~pinned, targets))
        {
            return true;
        }

        var pinnedPawns = pawns & pinned;
        while (pinnedPawns.IsNotEmpty())
        {
            var from = pinnedPawns.GetFirstSquare();
            if (HasPawnDestination(position, isWhite, Bitboard.Mask(from), targets & AttackTables.Line[(int)kingSquare * 64 + (int)from]))
            {
                return true;
            }

            pinnedPawns &= pinnedPawns - 1;
        }

        return false;
    }

    private static bool HasPawnDestination(Position position, bool isWhite, Bitboard pawns, Bitboard targets)
    {
        var them = isWhite ? position.BlackPieces : position.WhitePieces;
        var empty = ~position.AllPieces;
        Bitboard singlePushes = (isWhite ? pawns << 8 : pawns >> 8) & empty;
        Bitboard doublePushes = (isWhite ? singlePushes << 8 : singlePushes >> 8) & empty & (isWhite ? Rank4 : Rank5);
        var westPawns = pawns & ~Constants.FileA;
        var eastPawns = pawns & ~Constants.FileH;
        Bitboard westCaptures = (isWhite ? westPawns << 7 : westPawns >> 9) & them;
        Bitboard eastCaptures = (isWhite ? eastPawns << 9 : eastPawns >> 7) & them;

        return ((singlePushes | doublePushes | westCaptures | eastCaptures) & targets).IsNotEmpty();
    }

    private static bool HasEnPassantMove(Position position, bool isWhite, Square kingSquare)
    {
        var enPassantTarget = position.LegalEnPassantTarget;
        if (enPassantTarget == Square.None)
        {
            return false;
        }

        var candidates = (isWhite ? AttackTables.BlackPawnAttacks : AttackTables.WhitePawnAttacks)[(int)enPassantTarget]
            & (isWhite ? position.WhitePawns : position.BlackPawns);
        while (candidates.IsNotEmpty())
        {
            if (IsEnPassantLegal(position, isWhite, kingSquare, candidates.GetFirstSquare(), enPassantTarget))
            {
                return true;
            }

            candidates &= candidates - 1;
        }

        return false;
    }

    private const ulong Rank1 = 0xFFUL;
    private const ulong Rank4 = 0xFF000000UL;
    private const ulong Rank5 = 0xFF00000000UL;
    private const ulong Rank8 = 0xFF00000000000000UL;

    /// <summary>
    /// Generates pushes and captures for a set of pawns by shifting the whole set at once.
    /// Each destination set is split by the promotion rank; the origin is the destination minus the shift.
    /// </summary>
    private static int AddPawnMoves(Position position, Span<Move> moves, int count, bool isWhite, Bitboard pawns, Bitboard targets)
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
        if (quiet.IsNotEmpty())
        {
            var batch = MoveBatch.Reserve(moves, count, quiet);
            do
            {
                var to = quiet.GetFirstSquare();
                batch.Add(Move.CreateQuiet(to - push, to, pieceType));
                quiet &= quiet - 1;
            }
            while (quiet.IsNotEmpty());

            count = batch.Count;
        }

        if (doublePushes.IsNotEmpty())
        {
            var batch = MoveBatch.Reserve(moves, count, doublePushes);
            do
            {
                var to = doublePushes.GetFirstSquare();
                batch.Add(Move.CreateDoublePawnPush(to - 2 * push, to, pieceType));
                doublePushes &= doublePushes - 1;
            }
            while (doublePushes.IsNotEmpty());

            count = batch.Count;
        }

        count = AddPawnCaptures(position, moves, count, westCaptures & ~promotionRank, west, pieceType);
        count = AddPawnCaptures(position, moves, count, eastCaptures & ~promotionRank, east, pieceType);

        if (((singlePushes | westCaptures | eastCaptures) & promotionRank).IsEmpty())
        {
            return count;
        }

        var promotions = singlePushes & promotionRank;
        if (promotions.IsNotEmpty())
        {
            var batch = MoveBatch.Reserve(moves, count, promotions.Count() * 4);
            do
            {
                var to = promotions.GetFirstSquare();
                AddQuietPromotions(ref batch, to - push, to, pieceType);
                promotions &= promotions - 1;
            }
            while (promotions.IsNotEmpty());

            count = batch.Count;
        }

        count = AddPawnPromotionCaptures(position, moves, count, westCaptures & promotionRank, west, pieceType);
        return AddPawnPromotionCaptures(position, moves, count, eastCaptures & promotionRank, east, pieceType);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int AddPawnCaptures(Position position, Span<Move> moves, int count, Bitboard destinations, int offset, PieceType pieceType)
    {
        if (destinations.IsEmpty())
        {
            return count;
        }

        var batch = MoveBatch.Reserve(moves, count, destinations);
        ref var mailbox = ref MemoryMarshal.GetArrayDataReference(position.Mailbox);
        do
        {
            var to = destinations.GetFirstSquare();
            batch.Add(Move.CreateCapture(to - offset, to, pieceType, PieceOn(ref mailbox, to)));
            destinations &= destinations - 1;
        }
        while (destinations.IsNotEmpty());

        return batch.Count;
    }

    private static int AddPawnPromotionCaptures(Position position, Span<Move> moves, int count, Bitboard destinations, int offset, PieceType pieceType)
    {
        if (destinations.IsEmpty())
        {
            return count;
        }

        var batch = MoveBatch.Reserve(moves, count, destinations.Count() * 4);
        ref var mailbox = ref MemoryMarshal.GetArrayDataReference(position.Mailbox);
        do
        {
            var to = destinations.GetFirstSquare();
            AddCapturePromotions(ref batch, to - offset, to, pieceType, PieceOn(ref mailbox, to));
            destinations &= destinations - 1;
        }
        while (destinations.IsNotEmpty());

        return batch.Count;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AddQuietPromotions(ref MoveBatch batch, Square from, Square to, PieceType pieceType)
    {
        batch.Add(Move.CreatePromotion(from, to, pieceType, PromotedPieceType.Queen));
        batch.Add(Move.CreatePromotion(from, to, pieceType, PromotedPieceType.Rook));
        batch.Add(Move.CreatePromotion(from, to, pieceType, PromotedPieceType.Bishop));
        batch.Add(Move.CreatePromotion(from, to, pieceType, PromotedPieceType.Knight));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void AddCapturePromotions(ref MoveBatch batch, Square from, Square to, PieceType pieceType, PieceType capturedPieceType)
    {
        batch.Add(Move.CreatePromotion(from, to, pieceType, capturedPieceType, PromotedPieceType.Queen));
        batch.Add(Move.CreatePromotion(from, to, pieceType, capturedPieceType, PromotedPieceType.Rook));
        batch.Add(Move.CreatePromotion(from, to, pieceType, capturedPieceType, PromotedPieceType.Bishop));
        batch.Add(Move.CreatePromotion(from, to, pieceType, capturedPieceType, PromotedPieceType.Knight));
    }

    /// <summary>
    /// Plays the en passant capture on the occupancy and tests whether the king is attacked afterwards.
    /// This covers pins along any line (including the rank both pawns leave) and whether the capture
    /// resolves a check. No other move may use the en passant square as a check evasion.
    /// </summary>
    private static bool IsEnPassantLegal(Position position, bool isWhite, Square kingSquare, Square from, Square to)
    {
        var capturedSquare = isWhite ? to - 8 : to + 8;
        return !IsKingAttackedAfterMove(position, isWhite, kingSquare, from, to, Bitboard.Mask(capturedSquare));
    }

    private static int GenerateCastling(
        Position position,
        Span<Move> moves,
        int count,
        bool isWhite,
        Bitboard occupied,
        Bitboard kingDanger)
    {
        if (isWhite)
        {
            count = AddCastle(position, moves, count, CastlingRights.WhiteKingside, occupied, kingDanger);
            return AddCastle(position, moves, count, CastlingRights.WhiteQueenside, occupied, kingDanger);
        }

        count = AddCastle(position, moves, count, CastlingRights.BlackKingside, occupied, kingDanger);
        return AddCastle(position, moves, count, CastlingRights.BlackQueenside, occupied, kingDanger);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int AddCastle(
        Position position,
        Span<Move> moves,
        int count,
        CastlingRights right,
        Bitboard occupied,
        Bitboard kingDanger)
    {
        if (!position.CastlingRights.Contains(right))
        {
            return count;
        }

        ref readonly var path = ref position.CastlingLayout.GetCastlePath(right);
        if (occupied.DoesNotIntersect(path.MustBeEmpty)
            && kingDanger.DoesNotIntersect(path.MustBeSafe)
            && !IsCastlingRookAShield(position, CastlingLayout.WhiteRights.Contains(right), path.ShieldedFrom))
        {
            return MoveBatch.Write(moves, count, path.Castle);
        }

        return count;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool HoldsCastlingRight(Position position, bool isWhite)
    {
        return position.CastlingRights.Contains(isWhite ? CastlingLayout.WhiteRights : CastlingLayout.BlackRights);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsCastlingRookAShield(Position position, bool isWhite, Bitboard shieldedFrom)
    {
        return shieldedFrom.IsNotEmpty()
            && (isWhite ? position.BlackRooks | position.BlackQueens : position.WhiteRooks | position.WhiteQueens).Intersects(shieldedFrom);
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

    private ref struct MoveBatch
    {
        private const int MaxBitsPerBitboard = 64;

        private readonly ref Move _origin;
        private int _count;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private MoveBatch(ref Move origin, int count)
        {
            _origin = ref origin;
            _count = count;
        }

        internal readonly int Count => _count;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Add(Move move)
        {
            Unsafe.Add(ref _origin, (nint)(uint)_count) = move;
            _count++;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static MoveBatch Reserve(Span<Move> moves, int count, Bitboard destinations)
        {
            var remaining = moves.Length - count;
            if (remaining < MaxBitsPerBitboard && destinations.Count() > remaining)
            {
                throw CreateIndexOutOfRangeException();
            }

            return new MoveBatch(ref MemoryMarshal.GetReference(moves), count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static MoveBatch Reserve(Span<Move> moves, int count, int exactCount)
        {
            if (exactCount > moves.Length - count)
            {
                throw CreateIndexOutOfRangeException();
            }

            return new MoveBatch(ref MemoryMarshal.GetReference(moves), count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int Write(Span<Move> moves, int count, Move move)
        {
            if ((uint)count >= (uint)moves.Length)
            {
                throw CreateIndexOutOfRangeException();
            }

            Unsafe.Add(ref MemoryMarshal.GetReference(moves), (nint)(uint)count) = move;
            return count + 1;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static IndexOutOfRangeException CreateIndexOutOfRangeException() => new();
    }
}
