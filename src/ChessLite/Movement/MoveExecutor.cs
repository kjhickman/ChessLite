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

    internal Move LastMoveOrNull => _moveHistoryCount > 0 ? _moveHistory[_moveHistoryCount - 1].Move : Move.NullMove;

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
        var placed = move.PlacedPieceType;
        var movedByWhite = position.WhiteToMove;
        var mailbox = position.Mailbox;
        var hash = position.ZobristHash ^ Zobrist.SideToMoveKey;
        Bitboard enemy = 0;

        if (move.IsCapture)
        {
            var captured = move.CapturedPieceType;
            var capturedSquare = move.CaptureSquare;
            enemy = Bitboard.Mask(capturedSquare);
            position.GetMutablePieceBitboard(captured) ^= enemy;
            mailbox[(int)capturedSquare] = PieceType.None;
            var capturedKey = Zobrist.GetPieceKey(captured, capturedSquare);
            hash ^= capturedKey;
            if (captured is PieceType.WhitePawn or PieceType.BlackPawn)
            {
                position.PawnKey ^= capturedKey;
            }
        }

        var fromMask = Bitboard.Mask(from);
        var toMask = Bitboard.Mask(to);
        var own = fromMask | toMask;
        if (placed == piece)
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
            var rook = movedByWhite ? PieceType.WhiteRook : PieceType.BlackRook;
            var (rookFrom, rookTo) = move.GetCastlingRookSquares();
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

        if (movesPawn || move.IsCapture)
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

        var from = previousMove.From;
        var to = previousMove.To;
        var piece = previousMove.PieceType;
        var special = previousMove.SpecialMoveType;
        var placed = previousMove.PlacedPieceType;
        var movedByWhite = !position.WhiteToMove;
        var mailbox = position.Mailbox;
        Bitboard enemy = 0;

        var fromMask = Bitboard.Mask(from);
        var toMask = Bitboard.Mask(to);
        var own = fromMask | toMask;
        if (placed == piece)
        {
            position.GetMutablePieceBitboard(piece) ^= own;
        }
        else
        {
            position.GetMutablePieceBitboard(piece) ^= fromMask;
            position.GetMutablePieceBitboard(placed) ^= toMask;
        }

        mailbox[(int)to] = PieceType.None;
        mailbox[(int)from] = piece;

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
            mailbox[(int)capturedSquare] = captured;
            if (captured is PieceType.WhitePawn or PieceType.BlackPawn)
            {
                position.PawnKey ^= Zobrist.GetPieceKey(captured, capturedSquare);
            }
        }

        if (special is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle)
        {
            var rook = movedByWhite ? PieceType.WhiteRook : PieceType.BlackRook;
            var (rookFrom, rookTo) = previousMove.GetCastlingRookSquares();
            var rookMask = Bitboard.Mask(rookFrom) | Bitboard.Mask(rookTo);
            position.GetMutablePieceBitboard(rook) ^= rookMask;
            own |= rookMask;
            mailbox[(int)rookTo] = PieceType.None;
            mailbox[(int)rookFrom] = rook;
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

        position.SetEnPassantState(moveHistory.PreviousEnPassantState);
        position.CastlingRights = moveHistory.PreviousCastlingRights;
        position.HalfmoveClock = moveHistory.PreviousHalfmoveClock;
        position.FullmoveNumber = moveHistory.PreviousFullmoveNumberOrNullMovePly;
        position.SetWhiteToMove(movedByWhite);
        position.ZobristHash = moveHistory.PreviousZobristHash;
    }
}
