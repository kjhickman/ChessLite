using System.Diagnostics.CodeAnalysis;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class FenParser
{
    internal static bool TryParse(
        ReadOnlySpan<char> fen,
        [NotNullWhen(true)] out PositionSetup? setup)
    {
        if (!TryParseBoard(fen.Trim(), out setup, out var rest))
        {
            return false;
        }

        if (!TryParseClockFields(rest, setup))
        {
            setup = null;
            return false;
        }

        return true;
    }

    internal static bool TryParseBoard(
        ReadOnlySpan<char> text,
        [NotNullWhen(true)] out PositionSetup? setup,
        out ReadOnlySpan<char> rest)
    {
        var placement = NextField(ref text);
        var activeColor = NextField(ref text);
        var castlingRights = NextField(ref text);
        var enPassantTarget = NextField(ref text);
        rest = text;

        setup = PositionSetup.CreateEmpty();
        var parsed = !enPassantTarget.IsEmpty
            && TryParsePiecePlacement(placement, setup)
            && TryParseActiveColor(activeColor, setup)
            && TryParseCastlingRights(castlingRights, setup)
            && TryParseEnPassantTarget(enPassantTarget, setup);
        if (!parsed)
        {
            setup = null;
        }
        return parsed;
    }

    internal static bool TryParseClockFields(ReadOnlySpan<char> text, PositionSetup setup)
    {
        var halfmoveField = NextField(ref text);
        var fullmoveField = NextField(ref text);
        if (!text.TrimStart(' ').IsEmpty)
        {
            return false;
        }

        var halfmoveClock = 0;
        if (!halfmoveField.IsEmpty && !TryParseClock(halfmoveField, out halfmoveClock))
        {
            return false;
        }
        var fullmoveNumber = 1;
        if (!fullmoveField.IsEmpty && !TryParseClock(fullmoveField, out fullmoveNumber))
        {
            return false;
        }

        setup.HalfmoveClock = halfmoveClock;
        setup.FullmoveNumber = fullmoveNumber;
        return true;
    }

    internal static bool TryParseClock(ReadOnlySpan<char> text, out int value) => int.TryParse(text, out value);

    private static ReadOnlySpan<char> NextField(ref ReadOnlySpan<char> text)
    {
        text = text.TrimStart(' ');
        var end = text.IndexOf(' ');
        if (end < 0)
        {
            end = text.Length;
        }
        var field = text[..end];
        text = text[end..];
        return field;
    }

    private static bool TryParsePiecePlacement(ReadOnlySpan<char> placement, PositionSetup setup)
    {
        var rank = 7;
        var file = 0;
        var previousWasDigit = false;

        foreach (var c in placement)
        {
            if (c == '/')
            {
                if (file != 8 || rank == 0)
                {
                    return false;
                }
                rank--;
                file = 0;
                previousWasDigit = false;
                continue;
            }

            if (c is >= '1' and <= '8')
            {
                if (previousWasDigit)
                {
                    return false;
                }
                file += c - '0';
                if (file > 8)
                {
                    return false;
                }
                previousWasDigit = true;
                continue;
            }

            if (file >= 8)
            {
                return false;
            }

            var square = SquareExtensions.FromRankFile(rank, file++);
            var mask = Bitboard.Mask(square);
            switch (c)
            {
                case 'P': setup.WhitePawns |= mask; break;
                case 'N': setup.WhiteKnights |= mask; break;
                case 'B': setup.WhiteBishops |= mask; break;
                case 'R': setup.WhiteRooks |= mask; break;
                case 'Q': setup.WhiteQueens |= mask; break;
                case 'K': setup.WhiteKing |= mask; break;
                case 'p': setup.BlackPawns |= mask; break;
                case 'n': setup.BlackKnights |= mask; break;
                case 'b': setup.BlackBishops |= mask; break;
                case 'r': setup.BlackRooks |= mask; break;
                case 'q': setup.BlackQueens |= mask; break;
                case 'k': setup.BlackKing |= mask; break;
                default: return false;
            }
            previousWasDigit = false;
        }

        return rank == 0 && file == 8;
    }

    private static bool TryParseActiveColor(ReadOnlySpan<char> activeColor, PositionSetup setup)
    {
        if (activeColor.Length != 1)
        {
            return false;
        }

        switch (activeColor[0])
        {
            case 'w': setup.WhiteToMove = true; return true;
            case 'b': setup.WhiteToMove = false; return true;
            default: return false;
        }
    }

    private static bool TryParseCastlingRights(ReadOnlySpan<char> value, PositionSetup setup)
    {
        if (value.SequenceEqual("-"))
        {
            return true;
        }
        if (value.IsEmpty || value.Contains('-'))
        {
            return false;
        }

        var rights = CastlingRights.None;
        foreach (var c in value)
        {
            var right = c switch
            {
                'K' => CastlingRights.WhiteKingside,
                'Q' => CastlingRights.WhiteQueenside,
                'k' => CastlingRights.BlackKingside,
                'q' => CastlingRights.BlackQueenside,
                _ => CastlingRights.None,
            };
            if (right == CastlingRights.None || rights.Contains(right))
            {
                return false;
            }
            rights |= right;
        }

        setup.CastlingRights = rights;
        return true;
    }

    private static bool TryParseEnPassantTarget(ReadOnlySpan<char> value, PositionSetup setup)
    {
        if (value.SequenceEqual("-"))
        {
            return true;
        }
        if (value.Length != 2)
        {
            return false;
        }

        var file = value[0] - 'a';
        var rank = value[1] - '1';
        if (file is < 0 or > 7 || rank is < 0 or > 7)
        {
            return false;
        }

        setup.EnPassantTarget = SquareExtensions.FromRankFile(rank, file);
        return true;
    }
}
