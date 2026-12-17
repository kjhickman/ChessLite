using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace ChessLite.Parsing;

internal enum FenError : byte
{
    None,
    PiecePlacement,
    SideToMove,
    CastlingRights,
    EnPassantTarget,
    HalfmoveClock,
    FullmoveNumber,
    TrailingText,
    Operation,
    DuplicateOpcode,
}

internal static class FenParser
{
    private const int StandardKingFile = 4;

    internal static string Describe(FenError error) => error switch
    {
        FenError.PiecePlacement => "has an invalid piece placement",
        FenError.SideToMove => "has an invalid side to move",
        FenError.CastlingRights => "has invalid castling rights",
        FenError.EnPassantTarget => "has an invalid en passant target",
        FenError.HalfmoveClock => "has an invalid halfmove clock",
        FenError.FullmoveNumber => "has an invalid fullmove number",
        FenError.TrailingText => "has text after the fullmove number",
        FenError.Operation => "has an invalid operation",
        FenError.DuplicateOpcode => "repeats an opcode",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, null),
    };

    internal static bool TryParse(
        ReadOnlySpan<char> fen,
        [NotNullWhen(true)] out PositionBuilder? builder)
    {
        builder = TryParseSetup(fen, out var setup, out _) ? new PositionBuilder(in setup) : null;
        return builder is not null;
    }

    internal static bool TryParseSetup(ReadOnlySpan<char> fen, out PositionSetup setup, out FenError error) =>
        TryParseBoard(fen.Trim(), out setup, out var rest, out error) && TryParseClockFields(rest, ref setup, out error);

    internal static bool TryParseBoard(
        ReadOnlySpan<char> text,
        out PositionSetup setup,
        out ReadOnlySpan<char> rest,
        out FenError error)
    {
        var placement = NextField(ref text);
        var activeColor = NextField(ref text);
        var castlingRights = NextField(ref text);
        var enPassantTarget = NextField(ref text);
        rest = text;

        setup = new PositionSetup();
        error = !TryParsePiecePlacement(placement, ref setup) ? FenError.PiecePlacement
            : !TryParseActiveColor(activeColor, ref setup) ? FenError.SideToMove
            : !TryParseCastlingRights(castlingRights, ref setup) ? FenError.CastlingRights
            : !TryParseEnPassantTarget(enPassantTarget, ref setup) ? FenError.EnPassantTarget
            : FenError.None;
        return error == FenError.None;
    }

    internal static bool TryParseClockFields(ReadOnlySpan<char> text, ref PositionSetup setup, out FenError error)
    {
        var halfmoveField = NextField(ref text);
        var fullmoveField = NextField(ref text);

        var halfmoveClock = 0;
        var fullmoveNumber = 1;
        error = !halfmoveField.IsEmpty && !TryParseClock(halfmoveField, out halfmoveClock) ? FenError.HalfmoveClock
            : !fullmoveField.IsEmpty && !TryParseClock(fullmoveField, out fullmoveNumber) ? FenError.FullmoveNumber
            : !text.TrimStart().IsEmpty ? FenError.TrailingText
            : FenError.None;
        if (error != FenError.None)
        {
            return false;
        }

        setup.HalfmoveClock = halfmoveClock;
        setup.FullmoveNumber = fullmoveNumber;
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

    private static bool TryParsePiecePlacement(ReadOnlySpan<char> placement, ref PositionSetup setup)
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

            setup.Pieces[piece] |= Bitboard.Mask(SquareExtensions.FromRankFile(rank, file++));
            previousWasDigit = false;
        }

        return rank == 0 && file == 8;
    }

    private static bool TryParseActiveColor(ReadOnlySpan<char> activeColor, ref PositionSetup setup)
    {
        if (activeColor.Length != 1)
        {
            return false;
        }

        switch (activeColor[0])
        {
            case 'w': setup.SideToMove = PlayerColor.White; return true;
            case 'b': setup.SideToMove = PlayerColor.Black; return true;
            default: return false;
        }
    }

    private static bool TryParseCastlingRights(ReadOnlySpan<char> value, ref PositionSetup setup)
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
            if (!TryResolveCastlingRook(letter, in setup.Pieces, out var right, out var rook) || setup.CastlingRights.ContainsAny(right))
            {
                return false;
            }

            setup.CastlingRights |= right;
            setup.SetCastlingRook(right, rook);
        }

        return true;
    }

    private static bool TryResolveCastlingRook(char letter, in PieceBitboards pieces, out CastlingRights right, out Square rook)
    {
        var isWhite = char.IsAsciiLetterUpper(letter);
        var backRank = isWhite ? 0 : 7;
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

    private static bool TryParseEnPassantTarget(ReadOnlySpan<char> value, ref PositionSetup setup)
    {
        if (value.SequenceEqual("-"))
        {
            return true;
        }
        if (!Notation.TryParseSquare(value, out var target))
        {
            return false;
        }

        setup.EnPassantTarget = target;
        return true;
    }
}
