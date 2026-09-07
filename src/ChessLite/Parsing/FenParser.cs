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
        fen = fen.Trim();
        Span<Range> ranges = stackalloc Range[7];
        var fieldCount = fen.Split(ranges, ' ', StringSplitOptions.RemoveEmptyEntries);
        if (fieldCount is < 4 or > 6)
        {
            setup = null;
            return false;
        }

        setup = PositionSetup.CreateEmpty();
        var parsed = TryParsePiecePlacement(fen[ranges[0]], setup)
            && TryParseActiveColor(fen[ranges[1]], setup)
            && TryParseCastlingRights(fen[ranges[2]], setup)
            && TryParseEnPassantTarget(fen[ranges[3]], setup)
            && TryParseClocks(fen, ranges, fieldCount, setup);
        if (!parsed)
        {
            setup = null;
        }
        return parsed;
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

    private static bool TryParseClocks(
        ReadOnlySpan<char> fen,
        ReadOnlySpan<Range> ranges,
        int fieldCount,
        PositionSetup setup)
    {
        var halfmoveClock = 0;
        if (fieldCount >= 5 && !int.TryParse(fen[ranges[4]], out halfmoveClock))
        {
            return false;
        }
        var fullmoveNumber = 1;
        if (fieldCount >= 6 && !int.TryParse(fen[ranges[5]], out fullmoveNumber))
        {
            return false;
        }

        setup.HalfmoveClock = halfmoveClock;
        setup.FullmoveNumber = fullmoveNumber;
        return true;
    }
}
