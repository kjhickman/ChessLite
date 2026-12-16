using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using ChessLite.State;

namespace ChessLite.Movement;

internal sealed class GameHistory
{
    internal const int DefaultCapacity = 256;
    private const int ShortestRepetitionDistance = 4;

    private MoveRecord[] _records;
    private ulong[] _hashesBeforeMove;
    private int _count;
    private int _lastNullMovePly = -1;

    internal GameHistory(int capacity)
    {
        _records = new MoveRecord[capacity];
        _hashesBeforeMove = new ulong[capacity];
    }

    internal int Count => _count;

    internal bool HasActiveNullMove => _lastNullMovePly >= 0;

    internal Move LastMove => _count == 0 ? Move.NullMove : _records[_count - 1].Move;

    private int PliesFromNull => _lastNullMovePly < 0 ? _count : _count - _lastNullMovePly;

    internal GameHistory Clone()
    {
        var clone = new GameHistory(_records.Length);
        Array.Copy(_records, clone._records, _count);
        Array.Copy(_hashesBeforeMove, clone._hashesBeforeMove, _count);
        clone._count = _count;
        clone._lastNullMovePly = _lastNullMovePly;
        return clone;
    }

    internal void Clear()
    {
        _count = 0;
        _lastNullMovePly = -1;
    }

    internal IEnumerable<Move> GetMoves()
    {
        for (var i = 0; i < _count; i++)
        {
            yield return _records[i].Move;
        }
    }

    internal Move[] ToMoves()
    {
        var moves = new Move[_count];
        for (var ply = 0; ply < moves.Length; ply++)
        {
            moves[ply] = _records[ply].Move;
        }

        return moves;
    }

    internal void Rewind(Position position)
    {
        for (var ply = _count - 1; ply >= 0; ply--)
        {
            MoveExecutor.UndoMove(position, in _records[ply], _hashesBeforeMove[ply]);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void MakeMove(Position position, Move move)
    {
        Record(position, move);
        MoveExecutor.MakeMove(position, move);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void MakeNullMove(Position position)
    {
        Record(position, Move.NullMove);
        _lastNullMovePly = _count;
        MoveExecutor.MakeNullMove(position);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Move UndoMove(Position position)
    {
        if (_count == 0)
        {
            ThrowEmpty();
        }

        var ply = --_count;
        ref readonly var record = ref _records[ply];
        _lastNullMovePly = record.PreviousNullMovePly;
        MoveExecutor.UndoMove(position, in record, _hashesBeforeMove[ply]);
        return record.Move;
    }

    internal bool IsRepetition(Position position, int plyFromRoot)
    {
        var hashes = _hashesBeforeMove;
        var hash = position.ZobristHash;
        var newest = _count;
        var maxDistance = RepetitionWindow(position);
        var previousMatches = 0;

        for (var distance = ShortestRepetitionDistance; distance <= maxDistance; distance += 2)
        {
            if (hashes[newest - distance] != hash)
            {
                continue;
            }

            if (distance < plyFromRoot || ++previousMatches >= 2)
            {
                return true;
            }
        }

        return false;
    }

    internal int CountRepetitions(Position position, int stopAfter)
    {
        var hashes = _hashesBeforeMove;
        var hash = position.ZobristHash;
        var newest = _count;
        var maxDistance = RepetitionWindow(position);
        var occurrences = 1;

        for (var distance = ShortestRepetitionDistance; distance <= maxDistance; distance += 2)
        {
            if (hashes[newest - distance] != hash)
            {
                continue;
            }

            occurrences++;
            if (occurrences >= stopAfter)
            {
                break;
            }
        }

        return occurrences;
    }

    internal bool HasRepeatedPosition(Position position)
    {
        var hashes = _hashesBeforeMove;
        var newest = _count;
        var oldest = newest - RepetitionWindow(position);

        for (var later = newest; later >= oldest + ShortestRepetitionDistance; later--)
        {
            var hash = later == newest ? position.ZobristHash : hashes[later];
            for (var earlier = later - ShortestRepetitionDistance; earlier >= oldest; earlier -= 2)
            {
                if (hashes[earlier] == hash)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private int RepetitionWindow(Position position) => Math.Min(position.HalfmoveClock, PliesFromNull);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Record(Position position, Move move)
    {
        if (_count == _records.Length)
        {
            Grow();
        }

        _records[_count] = new MoveRecord(position, move, _lastNullMovePly);
        _hashesBeforeMove[_count] = position.ZobristHash;
        _count++;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Grow()
    {
        var capacity = _records.Length == 0 ? 4 : checked(_records.Length * 2);
        Array.Resize(ref _records, capacity);
        Array.Resize(ref _hashesBeforeMove, capacity);
    }

    [DoesNotReturn, MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowEmpty() => throw new InvalidOperationException("Move history is empty.");

    internal void CopyRepetitionWindowFrom(GameHistory source, Position position)
    {
        var window = source.RepetitionWindow(position);
        while (_hashesBeforeMove.Length < window)
        {
            Grow();
        }

        Array.Copy(source._hashesBeforeMove, source._count - window, _hashesBeforeMove, 0, window);
        _count = window;
        _lastNullMovePly = -1;
    }
}
