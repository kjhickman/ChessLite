using System.Runtime.CompilerServices;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Movement;

internal class MoveExecutor
{
    private MoveHistory[] _moveHistory;
    private int _moveHistoryCount;
    private int _lastNullMovePly = -1;

    internal int PliesFromNull => _lastNullMovePly < 0
        ? _moveHistoryCount
        : _moveHistoryCount - _lastNullMovePly;

    internal bool HasActiveNullMove => _lastNullMovePly >= 0;

    internal MoveExecutor(int historyCapacity = 256)
    {
        _moveHistory = new MoveHistory[historyCapacity];
    }

    internal void ClearMoveHistory()
    {
        _moveHistoryCount = 0;
        _lastNullMovePly = -1;
    }

    internal MoveExecutor Clone()
    {
        var clone = new MoveExecutor(_moveHistory.Length);
        Array.Copy(_moveHistory, clone._moveHistory, _moveHistoryCount);
        clone._moveHistoryCount = _moveHistoryCount;
        clone._lastNullMovePly = _lastNullMovePly;

        return clone;
    }

    internal void MakeMove(Position position, Move move)
    {
        SaveMoveHistory(position, move, position.FullmoveNumber);

        var from = move.From;
        var to = move.To;
        var piece = move.PieceType;
        var special = move.SpecialMoveType;
        var promotion = move.PromotionPieceType;
        var placed = promotion == PieceType.None ? piece : promotion;
        var movedByWhite = position.WhiteToMove;
        var mailbox = position.Mailbox;
        var hash = position.ZobristHash ^ Zobrist.SideToMoveKey;
        Bitboard enemy = 0;

        if (move.IsCapture)
        {
            var captured = move.CapturedPieceType;
            var capturedSquare = special == SpecialMoveType.EnPassant ? (Square)((int)to ^ 8) : to;
            enemy = Bitboard.Mask(capturedSquare);
            position.GetMutablePieceBitboard(captured) ^= enemy;
            mailbox[(int)capturedSquare] = PieceType.None;
            hash ^= Zobrist.GetPieceKey(captured, capturedSquare);
        }

        var fromMask = Bitboard.Mask(from);
        var toMask = Bitboard.Mask(to);
        var own = fromMask | toMask;
        if (promotion == PieceType.None)
        {
            position.GetMutablePieceBitboard(piece) ^= own;
        }
        else
        {
            position.GetMutablePieceBitboard(piece) ^= fromMask;
            position.GetMutablePieceBitboard(placed) ^= toMask;
        }

        mailbox[(int)from] = PieceType.None;
        mailbox[(int)to] = placed;
        hash ^= Zobrist.GetPieceKey(piece, from) ^ Zobrist.GetPieceKey(placed, to);

        if (special is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle)
        {
            var rook = movedByWhite ? PieceType.WhiteRook : PieceType.BlackRook;
            var rookFrom = special == SpecialMoveType.ShortCastle ? from + 3 : from - 4;
            var rookTo = special == SpecialMoveType.ShortCastle ? from + 1 : from - 1;
            var rookMask = Bitboard.Mask(rookFrom) | Bitboard.Mask(rookTo);
            position.GetMutablePieceBitboard(rook) ^= rookMask;
            own |= rookMask;
            mailbox[(int)rookFrom] = PieceType.None;
            mailbox[(int)rookTo] = rook;
            hash ^= Zobrist.GetPieceKey(rook, rookFrom) ^ Zobrist.GetPieceKey(rook, rookTo);
        }

        if (movedByWhite)
        {
            position.WhitePieces ^= own;
            position.BlackPieces ^= enemy;
        }
        else
        {
            position.BlackPieces ^= own;
            position.WhitePieces ^= enemy;
        }

        position.AllPieces ^= own ^ enemy;

        var previousRights = position.CastlingRights;
        var rights = previousRights & (CastlingRights)(CastlingRightsMask[(int)from] & CastlingRightsMask[(int)to]);
        if (rights != previousRights)
        {
            hash ^= Zobrist.GetCastlingKey(previousRights) ^ Zobrist.GetCastlingKey(rights);
            position.CastlingRights = rights;
        }

        if (position.HasLegalEnPassant)
        {
            hash ^= Zobrist.GetEnPassantKey(position.LegalEnPassantTarget);
        }

        if (piece is PieceType.WhitePawn or PieceType.BlackPawn || move.IsCapture)
        {
            position.HalfmoveClock = 0;
        }
        else if (position.HalfmoveClock < int.MaxValue)
        {
            position.HalfmoveClock++;
        }

        if (!movedByWhite && position.FullmoveNumber < int.MaxValue)
        {
            position.FullmoveNumber++;
        }

        position.SetWhiteToMove(!movedByWhite);

        if (special == SpecialMoveType.DoublePawnPush)
        {
            var epTarget = (Square)(((int)from + (int)to) >> 1);
            position.SetEnPassantState(epTarget, hasLegalEnPassant: false);
            var candidatePawns = movedByWhite
                ? AttackTables.WhitePawnAttacks[(int)epTarget] & position.BlackPawns
                : AttackTables.BlackPawnAttacks[(int)epTarget] & position.WhitePawns;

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

    internal void MakeNullMove(Position position)
    {
        var previousHash = position.ZobristHash;
        var previousLegalEnPassantTarget = position.LegalEnPassantTarget;

        SaveMoveHistory(position, Move.NullMove, _lastNullMovePly);
        _lastNullMovePly = _moveHistoryCount;

        position.SetEnPassantState(Square.None, hasLegalEnPassant: false);
        position.SetWhiteToMove(!position.WhiteToMove);
        position.ZobristHash = UpdateNullMoveZobristHash(previousHash, previousLegalEnPassantTarget);
    }

    internal IEnumerable<Move> GetMoveHistory()
    {
        for (var i = 0; i < _moveHistoryCount; i++)
        {
            yield return _moveHistory[i].Move;
        }
    }

    private void SaveMoveHistory(Position position, Move move, int previousFullmoveNumberOrNullMovePly)
    {
        EnsureMoveHistoryCapacity();

        ref var moveHistory = ref _moveHistory[_moveHistoryCount++];
        moveHistory.Move = move;
        moveHistory.PreviousCastlingRights = position.CastlingRights;
        moveHistory.PreviousEnPassantState = position.EnPassantState;
        moveHistory.PreviousHalfmoveClock = position.HalfmoveClock;
        moveHistory.PreviousFullmoveNumberOrNullMovePly = previousFullmoveNumberOrNullMovePly;
        moveHistory.PreviousZobristHash = position.ZobristHash;
    }

    private void EnsureMoveHistoryCapacity()
    {
        if (_moveHistoryCount < _moveHistory.Length)
        {
            return;
        }

        var newCapacity = _moveHistory.Length == 0 ? 4 : checked(_moveHistory.Length * 2);
        Array.Resize(ref _moveHistory, newCapacity);
    }

    // Castling rights kept when a move touches each square: a1/h1/a8/h8 drop one side, e1/e8 drop both.
    private static ReadOnlySpan<byte> CastlingRightsMask =>
    [
        0xFD, 0xFF, 0xFF, 0xFF, 0xFC, 0xFF, 0xFF, 0xFE,
        0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF,
        0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF,
        0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF,
        0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF,
        0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF,
        0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF,
        0xF7, 0xFF, 0xFF, 0xFF, 0xF3, 0xFF, 0xFF, 0xFB,
    ];

    /// <summary>
    /// Flips the squares a move touches in the combined occupancy bitboards. The same toggle makes and undoes the move.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ToggleOccupancy(Position position, Move move, bool moverIsWhite)
    {
        var to = Bitboard.Mask(move.To);
        var mover = Bitboard.Mask(move.From) | to;
        Bitboard captured = 0;
        switch (move.SpecialMoveType)
        {
            case SpecialMoveType.ShortCastle:
                mover |= moverIsWhite ? Constants.H1Mask | Constants.F1Mask : Constants.H8Mask | Constants.F8Mask;
                break;
            case SpecialMoveType.LongCastle:
                mover |= moverIsWhite ? Constants.A1Mask | Constants.D1Mask : Constants.A8Mask | Constants.D8Mask;
                break;
            case SpecialMoveType.EnPassant:
                captured = moverIsWhite ? (ulong)to >> 8 : (ulong)to << 8;
                break;
            default:
                if (move.IsCapture)
                {
                    captured = to;
                }
                break;
        }

        if (moverIsWhite)
        {
            position.WhitePieces ^= mover;
            position.BlackPieces ^= captured;
        }
        else
        {
            position.BlackPieces ^= mover;
            position.WhitePieces ^= captured;
        }

        position.AllPieces ^= mover ^ captured;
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

    internal void UndoMove(Position position)
    {
        if (_moveHistoryCount == 0)
        {
            throw new InvalidOperationException("Move history is empty.");
        }

        var moveHistory = _moveHistory[--_moveHistoryCount];
        var previousMove = moveHistory.Move;

        if (previousMove == Move.NullMove)
        {
            _lastNullMovePly = moveHistory.PreviousFullmoveNumberOrNullMovePly;
            position.SetEnPassantState(moveHistory.PreviousEnPassantState);
            position.CastlingRights = moveHistory.PreviousCastlingRights;
            position.HalfmoveClock = moveHistory.PreviousHalfmoveClock;
            position.SetWhiteToMove(!position.WhiteToMove);
            position.ZobristHash = moveHistory.PreviousZobristHash;
            return;
        }

        if (previousMove.SpecialMoveType != SpecialMoveType.None)
        {
            UndoSpecialMove(position, previousMove);
        }
        else if (previousMove.PromotionPieceType != PieceType.None)
        {
            UndoPromotionMove(position, previousMove);
        }
        else
        {
            UndoRegularMove(position, previousMove);
        }

        position.SetEnPassantState(moveHistory.PreviousEnPassantState);
        position.CastlingRights = moveHistory.PreviousCastlingRights;
        position.HalfmoveClock = moveHistory.PreviousHalfmoveClock;
        position.FullmoveNumber = moveHistory.PreviousFullmoveNumberOrNullMovePly;

        ToggleOccupancy(position, previousMove, !position.WhiteToMove);

        position.SetWhiteToMove(!position.WhiteToMove);
        position.ZobristHash = moveHistory.PreviousZobristHash;
    }

    private static void UndoSpecialMove(Position position, Move move)
    {
        switch (move.SpecialMoveType)
        {
            case SpecialMoveType.DoublePawnPush:
                UndoRegularMove(position, move); // Same logic as regular move
                break;
            case SpecialMoveType.EnPassant:
                UndoEnPassant(position, move);
                break;
            case SpecialMoveType.ShortCastle:
                UndoShortCastle(position, move);
                break;
            case SpecialMoveType.LongCastle:
                UndoLongCastle(position, move);
                break;
            case SpecialMoveType.None:
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private static void UndoPromotionMove(Position position, Move previousMove)
    {
        // Remove promoted piece
        var promotedPieceType = previousMove.PromotionPieceType;
        ref var promotedPieceBitboard = ref position.GetMutablePieceBitboard(promotedPieceType);
        promotedPieceBitboard = promotedPieceBitboard.ClearSquare(previousMove.To);

        // Restore pawn
        ref var pieceBitboard = ref position.GetMutablePieceBitboard(previousMove.PieceType);
        pieceBitboard = pieceBitboard.SetSquare(previousMove.From);

        if (previousMove.IsCapture)
        {
            // Restore captured piece
            ref var capturedPieceType = ref position.GetMutablePieceBitboard(previousMove.CapturedPieceType);
            capturedPieceType = capturedPieceType.SetSquare(previousMove.To);
        }

        // Update mailbox
        position.Mailbox[(int)previousMove.From] = previousMove.PieceType;
        position.Mailbox[(int)previousMove.To] = previousMove.IsCapture ? previousMove.CapturedPieceType : PieceType.None;
    }

    private static void UndoRegularMove(Position position, Move previousMove)
    {
        // Move piece back
        ref var pieceBitboard = ref position.GetMutablePieceBitboard(previousMove.PieceType);
        pieceBitboard = pieceBitboard.MoveSquare(previousMove.To, previousMove.From);

        if (previousMove.IsCapture)
        {
            // Restore captured piece
            ref var capturedPieceType = ref position.GetMutablePieceBitboard(previousMove.CapturedPieceType);
            capturedPieceType = capturedPieceType.SetSquare(previousMove.To);
        }

        // Update mailbox
        position.Mailbox[(int)previousMove.To] = previousMove.IsCapture ? previousMove.CapturedPieceType : PieceType.None;
        position.Mailbox[(int)previousMove.From] = previousMove.PieceType;
    }

    private static void UndoEnPassant(Position position, Move previousMove)
    {
        // Move piece back
        ref var pieceBitboard = ref position.GetMutablePieceBitboard(previousMove.PieceType);
        pieceBitboard = pieceBitboard.MoveSquare(previousMove.To, previousMove.From);

        // Restore captured piece
        ref var capturedPieceType = ref position.GetMutablePieceBitboard(previousMove.CapturedPieceType);
        var offset = previousMove.PieceType == PieceType.WhitePawn ? -8 : 8;
        var capturedPieceSquare = previousMove.To + offset;
        capturedPieceType = capturedPieceType.SetSquare(capturedPieceSquare);

        // Update mailbox
        position.Mailbox[(int)previousMove.From] = previousMove.PieceType;
        position.Mailbox[(int)previousMove.To] = PieceType.None;
        position.Mailbox[(int)capturedPieceSquare] = previousMove.CapturedPieceType;
    }

    private static void UndoShortCastle(Position position, Move previousMove)
    {
        if (previousMove.PieceType == PieceType.WhiteKing)
        {
            // Move white king back
            ref var whiteKingBitboard = ref position.GetMutablePieceBitboard(PieceType.WhiteKing);
            whiteKingBitboard = whiteKingBitboard.ClearSquares(Constants.G1Mask);
            whiteKingBitboard = whiteKingBitboard.SetSquares(Constants.E1Mask);

            // Move white rook back
            ref var whiteRookBitboard = ref position.GetMutablePieceBitboard(PieceType.WhiteRook);
            whiteRookBitboard = whiteRookBitboard.ClearSquares(Constants.F1Mask);
            whiteRookBitboard = whiteRookBitboard.SetSquares(Constants.H1Mask);

            // Update mailbox
            position.Mailbox[(int)Square.g1] = PieceType.None;
            position.Mailbox[(int)Square.e1] = PieceType.WhiteKing;
            position.Mailbox[(int)Square.f1] = PieceType.None;
            position.Mailbox[(int)Square.h1] = PieceType.WhiteRook;
        }
        else
        {
            // Move black king back
            ref var blackKingBitboard = ref position.GetMutablePieceBitboard(PieceType.BlackKing);
            blackKingBitboard = blackKingBitboard.ClearSquares(Constants.G8Mask);
            blackKingBitboard = blackKingBitboard.SetSquares(Constants.E8Mask);

            // Move black rook back
            ref var blackRookBitboard = ref position.GetMutablePieceBitboard(PieceType.BlackRook);
            blackRookBitboard = blackRookBitboard.ClearSquares(Constants.F8Mask);
            blackRookBitboard = blackRookBitboard.SetSquares(Constants.H8Mask);

            // Update mailbox
            position.Mailbox[(int)Square.g8] = PieceType.None;
            position.Mailbox[(int)Square.e8] = PieceType.BlackKing;
            position.Mailbox[(int)Square.f8] = PieceType.None;
            position.Mailbox[(int)Square.h8] = PieceType.BlackRook;
        }
    }

    private static void UndoLongCastle(Position position, Move previousMove)
    {
        if (previousMove.PieceType == PieceType.WhiteKing)
        {
            // Move white king back
            ref var whiteKingBitboard = ref position.GetMutablePieceBitboard(PieceType.WhiteKing);
            whiteKingBitboard = whiteKingBitboard.ClearSquares(Constants.C1Mask);
            whiteKingBitboard = whiteKingBitboard.SetSquares(Constants.E1Mask);

            // Move white rook back
            ref var whiteRookBitboard = ref position.GetMutablePieceBitboard(PieceType.WhiteRook);
            whiteRookBitboard = whiteRookBitboard.ClearSquares(Constants.D1Mask);
            whiteRookBitboard = whiteRookBitboard.SetSquares(Constants.A1Mask);

            // Update mailbox
            position.Mailbox[(int)Square.c1] = PieceType.None;
            position.Mailbox[(int)Square.e1] = PieceType.WhiteKing;
            position.Mailbox[(int)Square.d1] = PieceType.None;
            position.Mailbox[(int)Square.a1] = PieceType.WhiteRook;
        }
        else
        {
            // Move black king back
            ref var blackKingBitboard = ref position.GetMutablePieceBitboard(PieceType.BlackKing);
            blackKingBitboard = blackKingBitboard.ClearSquares(Constants.C8Mask);
            blackKingBitboard = blackKingBitboard.SetSquares(Constants.E8Mask);

            // Move black rook back
            ref var blackRookBitboard = ref position.GetMutablePieceBitboard(PieceType.BlackRook);
            blackRookBitboard = blackRookBitboard.ClearSquares(Constants.D8Mask);
            blackRookBitboard = blackRookBitboard.SetSquares(Constants.A8Mask);

            // Update mailbox
            position.Mailbox[(int)Square.c8] = PieceType.None;
            position.Mailbox[(int)Square.e8] = PieceType.BlackKing;
            position.Mailbox[(int)Square.d8] = PieceType.None;
            position.Mailbox[(int)Square.a8] = PieceType.BlackRook;
        }
    }
}
