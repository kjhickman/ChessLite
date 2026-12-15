using System.Globalization;
using ChessLite.Movement;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class MovetextToken
{
    private const int MaxMoveNumberLength = 10;
    private const string WhiteMoveNumberSuffix = ". ";
    private const string BlackMoveNumberSuffix = "... ";

    internal static readonly int MaxLength = MaxMoveNumberLength + BlackMoveNumberSuffix.Length + SanWriter.MaxLength;

    internal static int Write(Position position, Move move, bool numberBlackMove, Span<char> destination)
    {
        var length = 0;
        if (position.SideToMove == PlayerColor.White)
        {
            length = WriteMoveNumber(destination, position.FullmoveNumber, WhiteMoveNumberSuffix);
        }
        else if (numberBlackMove)
        {
            length = WriteMoveNumber(destination, position.FullmoveNumber, BlackMoveNumberSuffix);
        }

        length += SanWriter.WriteMove(position, move, destination[length..]);
        var givesCheck = AttackGeneration.GivesCheck(position, move);
        MoveExecutor.MakeMove(position, move);
        if (givesCheck)
        {
            destination[length++] = SanWriter.GetCheckSuffix(position);
        }

        return length;
    }

    private static int WriteMoveNumber(Span<char> destination, int number, string suffix)
    {
        number.TryFormat(destination, out var length, provider: CultureInfo.InvariantCulture);
        suffix.CopyTo(destination[length..]);
        return length + suffix.Length;
    }
}
