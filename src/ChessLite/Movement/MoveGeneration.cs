using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ChessLite;

internal static class MoveGeneration
{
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
        var us = position.SideToMove;
        var opponent = us.Opponent();
        var them = position.Occupancy(opponent);
        var enemyKing = position.Pieces(opponent, PieceKind.King);
        var occupied = position.AllPieces;
        var empty = ~occupied;
        var kingSquare = position.KingSquare(us);
        var checkers = ComputeCheckersAndPins(position, kingSquare, us, out var pinned);
        var promotionRank = us == PlayerColor.White ? Constants.Rank8 : Constants.Rank1;

        var capturableEnemyPieces = them & ~enemyKing;
        Bitboard captureSquares = (selection & MoveSelection.Captures) != 0 ? capturableEnemyPieces : 0;
        Bitboard quietSquares = (selection & MoveSelection.Quiets) != 0 ? empty : 0;
        Bitboard quietPromotionSquares = (selection & MoveSelection.QuietPromotions) != 0 ? empty & promotionRank : 0;
        var pieceSquares = captureSquares | quietSquares;
        var pawnSquares = captureSquares | (quietSquares & ~promotionRank) | quietPromotionSquares;
        var kingHasDestination = (AttackTables.GetKingAttacks(kingSquare) & pieceSquares).IsNotEmpty();
        var mayCastle = checkers.IsEmpty() && (selection & MoveSelection.Quiets) != 0 && HoldsCastlingRight(position, us);
        if (mayCastle && !kingHasDestination)
        {
            mayCastle = HasOpenCastlePath(position, us, occupied);
        }

        Bitboard kingDanger = kingHasDestination || mayCastle
            ? AttackGeneration.CalculateAttacksWithoutOpposingKing(position, opponent)
            : ulong.MaxValue;

        if ((checkers & (checkers - 1)) != 0)
        {
            return AddMoves(position, moves, 0, kingSquare, AttackTables.GetKingAttacks(kingSquare) & pieceSquares & ~kingDanger, them,
                PieceType.Of(us, PieceKind.King));
        }

        Bitboard evasion = checkers.IsEmpty()
            ? ulong.MaxValue
            : checkers | AttackTables.GetRayBetween(kingSquare, checkers.GetFirstSquare());
        var pieceTargets = pieceSquares & evasion;
        var pawnTargets = pawnSquares & evasion;

        var count = GeneratePawnMoves(position, moves, 0, us, kingSquare, pawnTargets, pinned,
            includeEnPassant: (selection & MoveSelection.Captures) != 0);

        var knights = position.Pieces(us, PieceKind.Knight) & ~pinned;
        var knightType = PieceType.Of(us, PieceKind.Knight);
        while (knights.IsNotEmpty())
        {
            var from = knights.GetFirstSquare();
            count = AddMoves(position, moves, count, from, AttackTables.GetKnightAttacks(from) & pieceTargets, them, knightType);
            knights &= knights - 1;
        }

        var bishops = position.Pieces(us, PieceKind.Bishop);
        var bishopType = PieceType.Of(us, PieceKind.Bishop);
        while (bishops.IsNotEmpty())
        {
            var from = bishops.GetFirstSquare();
            var destinations = MagicBitboards.GetBishopAttacks(from, occupied) & pieceTargets;
            count = AddMoves(position, moves, count, from, PinFilter(destinations, pinned, kingSquare, from), them, bishopType);
            bishops &= bishops - 1;
        }

        var rooks = position.Pieces(us, PieceKind.Rook);
        var rookType = PieceType.Of(us, PieceKind.Rook);
        while (rooks.IsNotEmpty())
        {
            var from = rooks.GetFirstSquare();
            var destinations = MagicBitboards.GetRookAttacks(from, occupied) & pieceTargets;
            count = AddMoves(position, moves, count, from, PinFilter(destinations, pinned, kingSquare, from), them, rookType);
            rooks &= rooks - 1;
        }

        var queens = position.Pieces(us, PieceKind.Queen);
        var queenType = PieceType.Of(us, PieceKind.Queen);
        while (queens.IsNotEmpty())
        {
            var from = queens.GetFirstSquare();
            var destinations = MagicBitboards.GetQueenAttacks(from, occupied) & pieceTargets;
            count = AddMoves(position, moves, count, from, PinFilter(destinations, pinned, kingSquare, from), them, queenType);
            queens &= queens - 1;
        }

        count = AddMoves(position, moves, count, kingSquare, AttackTables.GetKingAttacks(kingSquare) & pieceSquares & ~kingDanger, them,
            PieceType.Of(us, PieceKind.King));

        if (mayCastle)
        {
            count = GenerateCastling(position, moves, count, us, occupied, kingDanger);
        }

        return count;
    }

    internal static bool HasLegalMove(Position position) => HasLegalMove(position, out _);

    internal static bool HasLegalMove(Position position, out bool inCheck)
    {
        var us = position.SideToMove;
        var opponent = us.Opponent();
        var enemyKing = position.Pieces(opponent, PieceKind.King);
        var occupied = position.AllPieces;
        var kingSquare = position.KingSquare(us);
        var checkers = ComputeCheckersAndPins(position, kingSquare, us, out var pinned);
        inCheck = checkers.IsNotEmpty();
        var notOurs = ~(position.Occupancy(us) | enemyKing);
        var kingDestinations = AttackTables.GetKingAttacks(kingSquare) & notOurs;
        var targets = notOurs;

        if (inCheck)
        {
            if ((kingDestinations & ~AttackGeneration.CalculateAttacksWithoutOpposingKing(position, opponent)).IsNotEmpty())
            {
                return true;
            }

            if ((checkers & (checkers - 1)) != 0)
            {
                return false;
            }

            targets &= checkers | AttackTables.GetRayBetween(kingSquare, checkers.GetFirstSquare());
        }

        var hasPawnsOrPieces = position.Occupancy(us) != position.Pieces(us, PieceKind.King);
        if (hasPawnsOrPieces && HasPawnOrPieceMove(position, us, kingSquare, occupied, targets, pinned))
        {
            return true;
        }

        if (inCheck)
        {
            return false;
        }

        var kingDanger = AttackGeneration.CalculateAttacksWithoutOpposingKing(position, opponent);
        if ((kingDestinations & ~kingDanger).IsNotEmpty())
        {
            return true;
        }

        Span<Move> castling = stackalloc Move[2];
        return GenerateCastling(position, castling, 0, us, occupied, kingDanger) > 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool HasPawnOrPieceMove(Position position, PlayerColor us, Square kingSquare, Bitboard occupied, Bitboard targets, Bitboard pinned)
    {
        if (position.Pieces(us, PieceKind.Pawn).IsNotEmpty()
            && (HasPawnMove(position, us, kingSquare, targets, pinned) || position.HasLegalEnPassant))
        {
            return true;
        }

        var unpinned = ~pinned;
        var knights = position.Pieces(us, PieceKind.Knight);
        var bishops = position.Pieces(us, PieceKind.Bishop);
        var rooks = position.Pieces(us, PieceKind.Rook);
        var queens = position.Pieces(us, PieceKind.Queen);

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

        return false;
    }

    internal static bool TryGetLegalMove(Position position, Square from, Square to, PromotedPieceType promotion, out Move move)
    {
        move = Move.NullMove;
        if (!from.IsValid() || !to.IsValid())
        {
            return false;
        }

        var us = position.SideToMove;
        var piece = position.PieceOn(from);
        if (!IsOwnPiece(piece, us))
        {
            return false;
        }

        if (piece is PieceType.WhiteKing or PieceType.BlackKing)
        {
            return TryGetKingMove(position, us, from, to, promotion, out move);
        }

        var captured = position.PieceOn(to);
        if (IsOwnPiece(captured, us) || captured == PieceType.Of(us.Opponent(), PieceKind.King))
        {
            return false;
        }

        var kingSquare = position.KingSquare(us);
        return piece is PieceType.WhitePawn or PieceType.BlackPawn
            ? TryGetPawnMove(position, us, kingSquare, from, to, promotion, out move)
            : TryGetPieceMove(position, us, kingSquare, from, to, promotion, out move);
    }

    private static bool TryGetPawnMove(
        Position position,
        PlayerColor us,
        Square kingSquare,
        Square from,
        Square to,
        PromotedPieceType promotion,
        out Move move)
    {
        var isWhite = us == PlayerColor.White;
        var piece = PieceType.Of(us, PieceKind.Pawn);
        var captured = position.PieceOn(to);
        var forward = isWhite ? 8 : -8;
        var delta = (int)to - (int)from;
        move = Move.NullMove;

        if (captured == PieceType.None && delta == 2 * forward)
        {
            if (from.GetRank() != (isWhite ? 1 : 6)
                || promotion != PromotedPieceType.None
                || position.PieceOn(from + forward) != PieceType.None)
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
        else if (!AttackTables.GetPawnAttacks(from, us).Intersects(to))
        {
            return false;
        }
        else if (captured == PieceType.None)
        {
            if (to != position.LegalEnPassantTarget
                || promotion != PromotedPieceType.None
                || !LegalityChecker.IsEnPassantLegal(position, us, kingSquare, from, to))
            {
                return false;
            }

            move = Move.CreateEnPassant(from, to, us);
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

        if (LegalityChecker.IsKingAttackedAfterMove(position, us, kingSquare, from, to, Bitboard.Mask(to)))
        {
            move = Move.NullMove;
            return false;
        }

        return true;
    }

    private static bool TryGetKingMove(
        Position position,
        PlayerColor us,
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

        var captured = position.PieceOn(to);
        if (!AttackTables.GetKingAttacks(from).Intersects(to) || IsOwnPiece(captured, us))
        {
            return TryGetCastlingMove(position, us, from, to, out move);
        }

        if (captured == PieceType.Of(us.Opponent(), PieceKind.King)
            || LegalityChecker.IsKingAttackedAfterMove(position, us, to, from, to, Bitboard.Mask(to)))
        {
            return false;
        }

        move = CreateStandardMove(from, to, PieceType.Of(us, PieceKind.King), captured, PromotedPieceType.None);
        return true;
    }

    private static bool TryGetPieceMove(
        Position position,
        PlayerColor us,
        Square kingSquare,
        Square from,
        Square to,
        PromotedPieceType promotion,
        out Move move)
    {
        move = Move.NullMove;
        var piece = position.PieceOn(from);
        if (promotion != PromotedPieceType.None
            || !GetPieceAttacks(piece, from, position.AllPieces).Intersects(to)
            || LegalityChecker.IsKingAttackedAfterMove(position, us, kingSquare, from, to, Bitboard.Mask(to)))
        {
            return false;
        }

        move = CreateStandardMove(from, to, piece, position.PieceOn(to), PromotedPieceType.None);
        return true;
    }

    private static bool TryGetCastlingMove(Position position, PlayerColor us, Square from, Square to, out Move move)
    {
        Span<Move> castles = stackalloc Move[2];
        var count = GenerateCastling(position, us, castles);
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
        var count = GenerateCastling(position, position.SideToMove, castles);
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

    internal static bool TryGetLegalMoveWithRookCastle(
        Position position,
        Square from,
        Square to,
        PromotedPieceType promotion,
        out Move move)
    {
        if (promotion == PromotedPieceType.None
            && from == position.KingSquare(position.SideToMove)
            && TryGetLegalCastleWithRook(position, from, to, out move))
        {
            return true;
        }

        if (TryGetLegalMove(position, from, to, promotion, out move)
            && move.SpecialMoveType is not (SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle))
        {
            return true;
        }

        move = Move.NullMove;
        return false;
    }

    private static bool TryGetLegalCastleWithRook(Position position, Square kingFrom, Square rookFrom, out Move legalCastle)
    {
        Span<Move> castles = stackalloc Move[2];
        var count = GenerateCastling(position, position.SideToMove, castles);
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

    private static int GenerateCastling(Position position, PlayerColor us, Span<Move> castles)
    {
        if (!HoldsCastlingRight(position, us))
        {
            return 0;
        }

        return GenerateCastling(position, castles, 0, us, position.AllPieces,
            AttackGeneration.CalculateAttacksWithoutOpposingKing(position, us.Opponent()));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsOwnPiece(PieceType piece, PlayerColor us)
    {
        return piece != PieceType.None && piece.IsWhite() == (us == PlayerColor.White);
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
            PieceType.WhiteKnight or PieceType.BlackKnight => AttackTables.GetKnightAttacks(from),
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
            ? destinations & AttackTables.GetLine(kingSquare, from)
            : destinations;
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
            do
            {
                var to = captures.GetFirstSquare();
                batch.Add(Move.CreateCapture(from, to, pieceType, position.PieceOn(to)));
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
        PlayerColor us,
        Square kingSquare,
        Bitboard targets,
        Bitboard pinned,
        bool includeEnPassant)
    {
        var pawns = position.Pieces(us, PieceKind.Pawn);
        count = AddPawnMoves(position, moves, count, us, pawns & ~pinned, targets);

        var pinnedPawns = pawns & pinned;
        while (pinnedPawns.IsNotEmpty())
        {
            var from = pinnedPawns.GetFirstSquare();
            count = AddPawnMoves(position, moves, count, us, Bitboard.Mask(from), targets & AttackTables.GetLine(kingSquare, from));
            pinnedPawns &= pinnedPawns - 1;
        }

        var enPassantTarget = position.LegalEnPassantTarget;
        if (!includeEnPassant || enPassantTarget == Square.None)
        {
            return count;
        }

        var candidates = AttackTables.GetPawnAttacks(enPassantTarget, us.Opponent()) & pawns;
        while (candidates.IsNotEmpty())
        {
            var from = candidates.GetFirstSquare();
            if (IsEnPassantLegalOutOfLine(position, us, kingSquare, from, enPassantTarget))
            {
                count = MoveBatch.Write(moves, count, Move.CreateEnPassant(from, enPassantTarget, us));
            }

            candidates &= candidates - 1;
        }

        return count;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsEnPassantLegalOutOfLine(Position position, PlayerColor us, Square kingSquare, Square from, Square to) =>
        LegalityChecker.IsEnPassantLegal(position, us, kingSquare, from, to);

    private static bool HasPawnMove(Position position, PlayerColor us, Square kingSquare, Bitboard targets, Bitboard pinned)
    {
        var pawns = position.Pieces(us, PieceKind.Pawn);
        if (HasPawnDestination(position, us, pawns & ~pinned, targets))
        {
            return true;
        }

        var pinnedPawns = pawns & pinned;
        while (pinnedPawns.IsNotEmpty())
        {
            var from = pinnedPawns.GetFirstSquare();
            if (HasPawnDestination(position, us, Bitboard.Mask(from), targets & AttackTables.GetLine(kingSquare, from)))
            {
                return true;
            }

            pinnedPawns &= pinnedPawns - 1;
        }

        return false;
    }

    private static bool HasPawnDestination(Position position, PlayerColor us, Bitboard pawns, Bitboard targets)
    {
        var isWhite = us == PlayerColor.White;
        var them = position.Occupancy(us.Opponent());
        var empty = ~position.AllPieces;
        Bitboard singlePushes = (isWhite ? pawns << 8 : pawns >> 8) & empty;
        Bitboard doublePushes = (isWhite ? singlePushes << 8 : singlePushes >> 8) & empty & (isWhite ? Constants.Rank4 : Constants.Rank5);
        var westPawns = pawns & ~Constants.FileA;
        var eastPawns = pawns & ~Constants.FileH;
        Bitboard westCaptures = (isWhite ? westPawns << 7 : westPawns >> 9) & them;
        Bitboard eastCaptures = (isWhite ? eastPawns << 9 : eastPawns >> 7) & them;

        return ((singlePushes | doublePushes | westCaptures | eastCaptures) & targets).IsNotEmpty();
    }

    /// <summary>
    /// Generates pushes and captures for a set of pawns by shifting the whole set at once.
    /// Each destination set is split by the promotion rank; the origin is the destination minus the shift.
    /// </summary>
    private static int AddPawnMoves(Position position, Span<Move> moves, int count, PlayerColor us, Bitboard pawns, Bitboard targets)
    {
        var isWhite = us == PlayerColor.White;
        var pieceType = PieceType.Of(us, PieceKind.Pawn);
        var them = position.Occupancy(us.Opponent());
        var empty = ~position.AllPieces;
        var promotionRank = isWhite ? Constants.Rank8 : Constants.Rank1;

        Bitboard singlePushes = (isWhite ? pawns << 8 : pawns >> 8) & empty;
        Bitboard doublePushes = (isWhite ? singlePushes << 8 : singlePushes >> 8) & empty & (isWhite ? Constants.Rank4 : Constants.Rank5) & targets;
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
        do
        {
            var to = destinations.GetFirstSquare();
            batch.Add(Move.CreateCapture(to - offset, to, pieceType, position.PieceOn(to)));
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
        do
        {
            var to = destinations.GetFirstSquare();
            AddCapturePromotions(ref batch, to - offset, to, pieceType, position.PieceOn(to));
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

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int GenerateCastling(
        Position position,
        Span<Move> moves,
        int count,
        PlayerColor us,
        Bitboard occupied,
        Bitboard kingDanger)
    {
        if (us == PlayerColor.White)
        {
            count = AddCastle(position, moves, count, PlayerColor.White, CastlingRights.WhiteKingside, occupied, kingDanger);
            return AddCastle(position, moves, count, PlayerColor.White, CastlingRights.WhiteQueenside, occupied, kingDanger);
        }

        count = AddCastle(position, moves, count, PlayerColor.Black, CastlingRights.BlackKingside, occupied, kingDanger);
        return AddCastle(position, moves, count, PlayerColor.Black, CastlingRights.BlackQueenside, occupied, kingDanger);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int AddCastle(
        Position position,
        Span<Move> moves,
        int count,
        PlayerColor us,
        CastlingRights right,
        Bitboard occupied,
        Bitboard kingDanger)
    {
        if (!IsCastlePathOpen(position, right, occupied))
        {
            return count;
        }

        ref readonly var path = ref position.CastlingLayout.GetCastlePath(right);
        if (kingDanger.DoesNotIntersect(path.MustBeSafe) && !IsCastlingRookAShield(position, us, path.ShieldedFrom))
        {
            return MoveBatch.Write(moves, count, path.Castle);
        }

        return count;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool HasOpenCastlePath(Position position, PlayerColor us, Bitboard occupied)
    {
        return us == PlayerColor.White
            ? IsCastlePathOpen(position, CastlingRights.WhiteKingside, occupied) || IsCastlePathOpen(position, CastlingRights.WhiteQueenside, occupied)
            : IsCastlePathOpen(position, CastlingRights.BlackKingside, occupied) || IsCastlePathOpen(position, CastlingRights.BlackQueenside, occupied);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsCastlePathOpen(Position position, CastlingRights right, Bitboard occupied)
    {
        return position.CastlingRights.ContainsAny(right)
            && occupied.DoesNotIntersect(position.CastlingLayout.GetCastlePath(right).MustBeEmpty);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool HoldsCastlingRight(Position position, PlayerColor us)
    {
        return position.CastlingRights.ContainsAny(CastlingLayout.RightsOf(us));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsCastlingRookAShield(Position position, PlayerColor us, Bitboard shieldedFrom)
    {
        return shieldedFrom.IsNotEmpty() && position.OrthogonalSliders(us.Opponent()).Intersects(shieldedFrom);
    }

    internal static Bitboard GetPinnedPieces(Position position)
    {
        var us = position.SideToMove;
        ComputeCheckersAndPins(position, position.KingSquare(us), us, out var pinned);
        return pinned;
    }

    /// <summary>
    /// Returns the pieces giving check and sets <paramref name="pinned"/> to the friendly pieces
    /// that are the only blocker between the king and an enemy slider.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Bitboard ComputeCheckersAndPins(Position position, Square kingSquare, PlayerColor us, out Bitboard pinned)
    {
        var opponent = us.Opponent();
        var enemyBishopsQueens = position.DiagonalSliders(opponent);
        var enemyRooksQueens = position.OrthogonalSliders(opponent);
        var friendlyPieces = position.Occupancy(us);

        var checkers = AttackGeneration.GetNonSliderAttackers(position, kingSquare, opponent);

        var candidatePinners = (MagicBitboards.GetBishopAttacks(kingSquare, 0) & enemyBishopsQueens)
            | (MagicBitboards.GetRookAttacks(kingSquare, 0) & enemyRooksQueens);

        pinned = 0;
        while (candidatePinners.IsNotEmpty())
        {
            var pinnerSquare = candidatePinners.GetFirstSquare();
            var blockers = AttackTables.GetRayBetween(kingSquare, pinnerSquare) & position.AllPieces;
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

    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static ArgumentException CreateSpanTooShortException() =>
        new("The span has no room for every move written. A span of Move.MaxLegalMoves moves always suffices.", "moves");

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
                throw CreateSpanTooShortException();
            }

            return new MoveBatch(ref MemoryMarshal.GetReference(moves), count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static MoveBatch Reserve(Span<Move> moves, int count, int exactCount)
        {
            if (exactCount > moves.Length - count)
            {
                throw CreateSpanTooShortException();
            }

            return new MoveBatch(ref MemoryMarshal.GetReference(moves), count);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static int Write(Span<Move> moves, int count, Move move)
        {
            if ((uint)count >= (uint)moves.Length)
            {
                throw CreateSpanTooShortException();
            }

            Unsafe.Add(ref MemoryMarshal.GetReference(moves), (nint)(uint)count) = move;
            return count + 1;
        }
    }
}
