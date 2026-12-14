using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class FenParser
{
    private const int StandardKingFile = 4;

    internal static bool TryParse(
        ReadOnlySpan<char> fen,
        [NotNullWhen(true)] out PositionBuilder? builder)
    {
        if (!TryParseBoard(fen.Trim(), out builder, out var rest))
        {
            return false;
        }

        if (!TryParseClockFields(rest, builder))
        {
            builder = null;
            return false;
        }

        return true;
    }

    internal static bool TryParseBoard(
        ReadOnlySpan<char> text,
        [NotNullWhen(true)] out PositionBuilder? builder,
        out ReadOnlySpan<char> rest)
    {
        var placement = NextField(ref text);
        var activeColor = NextField(ref text);
        var castlingRights = NextField(ref text);
        var enPassantTarget = NextField(ref text);
        rest = text;

        builder = PositionBuilder.CreateEmpty();
        var parsed = !enPassantTarget.IsEmpty
            && TryParsePiecePlacement(placement, builder)
            && TryParseActiveColor(activeColor, builder)
            && TryParseCastlingRights(castlingRights, builder)
            && TryParseEnPassantTarget(enPassantTarget, builder);
        if (!parsed)
        {
            builder = null;
        }
        return parsed;
    }

    internal static bool TryParseClockFields(ReadOnlySpan<char> text, PositionBuilder builder)
    {
        var halfmoveField = NextField(ref text);
        var fullmoveField = NextField(ref text);
        if (!text.TrimStart().IsEmpty)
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

        builder.SetHalfmoveClock(halfmoveClock).SetFullmoveNumber(fullmoveNumber);
        return true;
    }

    internal static bool TryParseClock(ReadOnlySpan<char> text, out int value) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);

    private static ReadOnlySpan<char> NextField(ref ReadOnlySpan<char> text)
    {
        text = text.TrimStart();
        var end = 0;
        while (end < text.Length && !char.IsWhiteSpace(text[end]))
        {
            end++;
        }
        var field = text[..end];
        text = text[end..];
        return field;
    }

    private static bool TryParsePiecePlacement(ReadOnlySpan<char> placement, PositionBuilder builder)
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

            if (file >= 8 || !Notation.TryParsePiece(c, out var piece))
            {
                return false;
            }

            builder.Pieces[piece] |= Bitboard.Mask(SquareExtensions.FromRankFile(rank, file++));
            previousWasDigit = false;
        }

        return rank == 0 && file == 8;
    }

    private static bool TryParseActiveColor(ReadOnlySpan<char> activeColor, PositionBuilder builder)
    {
        if (activeColor.Length != 1)
        {
            return false;
        }

        switch (activeColor[0])
        {
            case 'w': builder.SetSideToMove(PlayerColor.White); return true;
            case 'b': builder.SetSideToMove(PlayerColor.Black); return true;
            default: return false;
        }
    }

    private static bool TryParseCastlingRights(ReadOnlySpan<char> value, PositionBuilder builder)
    {
        if (value.SequenceEqual("-"))
        {
            return true;
        }
        if (value.IsEmpty)
        {
            return false;
        }

        foreach (var letter in value)
        {
            if (!TryResolveCastlingRook(letter, builder, out var right, out var rook) || builder.CastlingRights.Contains(right))
            {
                return false;
            }

            builder.SetCastlingRights(builder.CastlingRights | right).SetCastlingRook(right, rook);
        }

        return true;
    }

    private static bool TryResolveCastlingRook(char letter, PositionBuilder builder, out CastlingRights right, out Square rook)
    {
        var isWhite = char.IsAsciiLetterUpper(letter);
        var backRank = isWhite ? 0 : 7;
        var pieces = builder.Pieces;
        var color = PlayerColor.FromIsWhite(isWhite);
        var kingOnBackRank = pieces[color, PieceKind.King] & Bitboard.GetRankMask(backRank);
        var king = kingOnBackRank.IsEmpty()
            ? SquareExtensions.FromRankFile(backRank, StandardKingFile)
            : kingOnBackRank.GetFirstSquare();
        var lowercase = char.ToLowerInvariant(letter);
        bool kingside;
        switch (lowercase)
        {
            case 'k' or 'q':
                kingside = lowercase == 'k';
                rook = CastlingLayout.FindOutermostRook(pieces[color, PieceKind.Rook], king, kingside);
                break;
            case >= 'a' and <= 'h':
                rook = SquareExtensions.FromRankFile(backRank, lowercase - 'a');
                kingside = rook > king;
                break;
            default:
                right = CastlingRights.None;
                rook = Square.None;
                return false;
        }

        right = (isWhite, kingside) switch
        {
            (true, true) => CastlingRights.WhiteKingside,
            (true, false) => CastlingRights.WhiteQueenside,
            (false, true) => CastlingRights.BlackKingside,
            (false, false) => CastlingRights.BlackQueenside,
        };
        return true;
    }

    private static bool TryParseEnPassantTarget(ReadOnlySpan<char> value, PositionBuilder builder)
    {
        if (value.SequenceEqual("-"))
        {
            return true;
        }
        if (!Notation.TryParseSquare(value, out var target))
        {
            return false;
        }

        builder.SetEnPassantTarget(target);
        return true;
    }
}
