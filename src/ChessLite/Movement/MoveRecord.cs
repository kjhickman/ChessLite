using System.Runtime.InteropServices;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Movement;

[StructLayout(LayoutKind.Auto)]
internal readonly struct MoveRecord
{
    internal readonly Move Move;
    internal readonly CastlingRights PreviousCastlingRights;
    internal readonly int PreviousEnPassantState;
    internal readonly int PreviousHalfmoveClock;
    internal readonly int PreviousFullmoveNumber;
    internal readonly int PreviousNullMovePly;

    internal MoveRecord(Position position, Move move, int previousNullMovePly)
    {
        Move = move;
        PreviousCastlingRights = position.CastlingRights;
        PreviousEnPassantState = position.EnPassantState;
        PreviousHalfmoveClock = position.HalfmoveClock;
        PreviousFullmoveNumber = position.FullmoveNumber;
        PreviousNullMovePly = previousNullMovePly;
    }
}
