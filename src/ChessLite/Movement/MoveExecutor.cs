using System.Runtime.CompilerServices;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Movement;

internal static class MoveExecutor
{
    internal static void MakeMove(Position position, Move move)
    {
        var from = move.From;
        var to = move.To;
        var piece = move.PieceType;
        var special = move.SpecialMoveType;
        var placed = move.PlacedPieceType;
        var mover = position.SideToMove;
        var opponent = mover.Opponent();
        var hash = position.ZobristHash ^ Zobrist.SideToMoveKey;
        Bitboard enemy = 0;

        if (move.IsCapture)
        {
            var captured = move.CapturedPieceType;
            var capturedSquare = move.CaptureSquare;
            enemy = Bitboard.Mask(capturedSquare);
            position.GetMutablePieceBitboard(captured) ^= enemy;
            position.SetPieceOn(capturedSquare, PieceType.None);
            var capturedKey = Zobrist.GetPieceKey(captured, capturedSquare);
            hash ^= capturedKey;
            if (captured is PieceType.WhitePawn or PieceType.BlackPawn)
            {
                position.PawnKey ^= capturedKey;
            }
        }

        var fromMask = Bitboard.Mask(from);
        var toMask = Bitboard.Mask(to);
        var own = fromMask ^ toMask;
        if (placed == piece)
        {
            position.GetMutablePieceBitboard(piece) ^= own;
        }
        else
        {
            position.GetMutablePieceBitboard(piece) ^= fromMask;
            position.GetMutablePieceBitboard(placed) ^= toMask;
        }

        position.SetPieceOn(from, PieceType.None);
        var fromKey = Zobrist.GetPieceKey(piece, from);
        var toKey = Zobrist.GetPieceKey(placed, to);
        hash ^= fromKey ^ toKey;

        var movesPawn = piece is PieceType.WhitePawn or PieceType.BlackPawn;
        if (movesPawn)
        {
            position.PawnKey ^= placed == piece ? fromKey ^ toKey : fromKey;
        }

        if (special is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle)
        {
            var rook = PieceType.Of(mover, PieceKind.Rook);
            var (rookFrom, rookTo) = move.GetCastlingRookSquares();
            var rookMask = Bitboard.Mask(rookFrom) ^ Bitboard.Mask(rookTo);
            position.GetMutablePieceBitboard(rook) ^= rookMask;
            own ^= rookMask;
            position.SetPieceOn(rookFrom, PieceType.None);
            position.SetPieceOn(rookTo, rook);
            hash ^= Zobrist.GetPieceKey(rook, rookFrom) ^ Zobrist.GetPieceKey(rook, rookTo);
        }

        position.SetPieceOn(to, placed);

        position.ToggleOccupancy(mover, own, enemy);

        var previousRights = position.CastlingRights;
        var castlingLayout = position.CastlingLayout;
        var rights = previousRights & castlingLayout.GetRightsKeptByMove(from, to);
        if (rights != previousRights)
        {
            hash ^= castlingLayout.GetCastlingKey(previousRights) ^ castlingLayout.GetCastlingKey(rights);
            position.CastlingRights = rights;
        }

        if (position.HasLegalEnPassant)
        {
            hash ^= Zobrist.GetEnPassantKey(position.LegalEnPassantTarget);
        }

        if (movesPawn || move.IsCapture)
        {
            position.HalfmoveClock = 0;
        }
        else if (position.HalfmoveClock < int.MaxValue)
        {
            position.HalfmoveClock++;
        }

        if (mover == PlayerColor.Black && position.FullmoveNumber < int.MaxValue)
        {
            position.FullmoveNumber++;
        }

        position.SideToMove = opponent;

        if (special == SpecialMoveType.DoublePawnPush)
        {
            var epTarget = (Square)(((int)from + (int)to) >> 1);
            position.SetEnPassantState(epTarget, hasLegalEnPassant: false);
            var candidatePawns = AttackTables.GetPawnAttacks(epTarget, mover) & position.Pieces(opponent, PieceKind.Pawn);

            if (candidatePawns.IsNotEmpty()
                && LegalityChecker.HasLegalEnPassantAfterDoublePawnPush(position, candidatePawns))
            {
                position.SetEnPassantState(epTarget, hasLegalEnPassant: true);
                hash ^= Zobrist.GetEnPassantKey(epTarget);
            }
        }
        else
        {
            position.SetEnPassantState((int)Square.None);
        }

        position.ZobristHash = hash;
    }

    internal static void MakeNullMove(Position position)
    {
        var previousHash = position.ZobristHash;
        var previousLegalEnPassantTarget = position.LegalEnPassantTarget;

        position.SetEnPassantState(Square.None, hasLegalEnPassant: false);
        position.SideToMove = position.SideToMove.Opponent();
        position.ZobristHash = UpdateNullMoveZobristHash(previousHash, previousLegalEnPassantTarget);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong UpdateNullMoveZobristHash(ulong previousHash, Square previousLegalEnPassantTarget)
    {
        var hash = previousHash;

        if (previousLegalEnPassantTarget != Square.None)
        {
            hash ^= Zobrist.GetEnPassantKey(previousLegalEnPassantTarget);
        }

        hash ^= Zobrist.SideToMoveKey;
        return hash;
    }

    internal static void UndoMove(Position position, in MoveRecord record, ulong previousHash)
    {
        var previousMove = record.Move;

        if (previousMove == Move.NullMove)
        {
            position.SetEnPassantState(record.PreviousEnPassantState);
            position.CastlingRights = record.PreviousCastlingRights;
            position.HalfmoveClock = record.PreviousHalfmoveClock;
            position.SideToMove = position.SideToMove.Opponent();
            position.ZobristHash = previousHash;
            return;
        }

        var from = previousMove.From;
        var to = previousMove.To;
        var piece = previousMove.PieceType;
        var special = previousMove.SpecialMoveType;
        var placed = previousMove.PlacedPieceType;
        var mover = position.SideToMove.Opponent();
        Bitboard enemy = 0;

        var fromMask = Bitboard.Mask(from);
        var toMask = Bitboard.Mask(to);
        var own = fromMask ^ toMask;
        if (placed == piece)
        {
            position.GetMutablePieceBitboard(piece) ^= own;
        }
        else
        {
            position.GetMutablePieceBitboard(piece) ^= fromMask;
            position.GetMutablePieceBitboard(placed) ^= toMask;
        }

        position.SetPieceOn(to, PieceType.None);

        if (piece is PieceType.WhitePawn or PieceType.BlackPawn)
        {
            position.PawnKey ^= Zobrist.GetPieceKey(piece, from)
                ^ (placed == piece ? Zobrist.GetPieceKey(piece, to) : 0);
        }

        if (previousMove.IsCapture)
        {
            var captured = previousMove.CapturedPieceType;
            var capturedSquare = previousMove.CaptureSquare;
            enemy = Bitboard.Mask(capturedSquare);
            position.GetMutablePieceBitboard(captured) ^= enemy;
            position.SetPieceOn(capturedSquare, captured);
            if (captured is PieceType.WhitePawn or PieceType.BlackPawn)
            {
                position.PawnKey ^= Zobrist.GetPieceKey(captured, capturedSquare);
            }
        }

        if (special is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle)
        {
            var rook = PieceType.Of(mover, PieceKind.Rook);
            var (rookFrom, rookTo) = previousMove.GetCastlingRookSquares();
            var rookMask = Bitboard.Mask(rookFrom) ^ Bitboard.Mask(rookTo);
            position.GetMutablePieceBitboard(rook) ^= rookMask;
            own ^= rookMask;
            position.SetPieceOn(rookTo, PieceType.None);
            position.SetPieceOn(rookFrom, rook);
        }

        position.SetPieceOn(from, piece);

        position.ToggleOccupancy(mover, own, enemy);

        position.SetEnPassantState(record.PreviousEnPassantState);
        position.CastlingRights = record.PreviousCastlingRights;
        position.HalfmoveClock = record.PreviousHalfmoveClock;
        position.FullmoveNumber = record.PreviousFullmoveNumber;
        position.SideToMove = mover;
        position.ZobristHash = previousHash;
    }
}
