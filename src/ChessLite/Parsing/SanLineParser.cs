using System.Collections.Immutable;
using System.Globalization;
using System.Runtime.InteropServices;

namespace ChessLite.Parsing;

internal static class SanLineParser
{
    private const int WhiteMoveNumberDots = 1;
    private const int BlackMoveNumberDots = 3;

    [ThreadStatic]
    private static Position? t_scratch;

    [ThreadStatic]
    private static List<Move>? t_moves;

    internal static bool TryParse(Position from, ReadOnlySpan<char> line, out ImmutableArray<Move> moves)
    {
        var position = t_scratch ??= new Position(initializeStartingPosition: false);
        position.CopyFrom(from);
        var played = t_moves ??= [];
        played.Clear();
        var index = 0;
        var numberAwaitsMove = false;
        while (true)
        {
            var token = PgnLexer.Next(line, ref index, skipEscapeLines: false);
            if (token.Kind == PgnTokenKind.End)
            {
                break;
            }

            if (token.Kind != PgnTokenKind.Symbol)
            {
                return Fail(out moves);
            }

            var symbol = token.Body(line);
            if (TryTakeMoveNumber(ref symbol, out var number, out var dots))
            {
                if (numberAwaitsMove || !NumberMatches(position, number, dots))
                {
                    return Fail(out moves);
                }

                numberAwaitsMove = symbol.IsEmpty;
                if (numberAwaitsMove)
                {
                    continue;
                }
            }

            if (!SanParser.TryMatch(position, symbol, out var move, out _))
            {
                return Fail(out moves);
            }

            MoveExecutor.MakeMove(position, move);
            played.Add(move);
            numberAwaitsMove = false;
        }

        if (numberAwaitsMove)
        {
            return Fail(out moves);
        }

        moves = ImmutableArray.Create(CollectionsMarshal.AsSpan(played));
        return true;
    }

    private static bool TryTakeMoveNumber(ref ReadOnlySpan<char> symbol, out ReadOnlySpan<char> number, out int dots)
    {
        var digits = 0;
        while (digits < symbol.Length && char.IsAsciiDigit(symbol[digits]))
        {
            digits++;
        }

        if (digits == 0 || digits == symbol.Length || symbol[digits] != '.')
        {
            number = default;
            dots = 0;
            return false;
        }

        var afterDots = symbol[digits..].IndexOfAnyExcept('.');
        dots = afterDots < 0 ? symbol.Length - digits : afterDots;
        number = symbol[..digits];
        symbol = symbol[(digits + dots)..];
        return true;
    }

    private static bool NumberMatches(Position position, ReadOnlySpan<char> number, int dots)
    {
        var expectedDots = position.SideToMove == PlayerColor.White ? WhiteMoveNumberDots : BlackMoveNumberDots;
        return dots == expectedDots
            && int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            && value == position.FullmoveNumber;
    }

    private static bool Fail(out ImmutableArray<Move> moves)
    {
        moves = ImmutableArray<Move>.Empty;
        return false;
    }
}
