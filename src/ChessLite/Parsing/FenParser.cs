using System.Diagnostics.CodeAnalysis;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class FenParser
{
    private const int StandardKingFile = 4;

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

            if (file >= 8 || !Notation.TryParsePiece(c, out var piece))
            {
                return false;
            }

            var mask = Bitboard.Mask(SquareExtensions.FromRankFile(rank, file++));
            switch (piece)
            {
                case PieceType.WhitePawn: setup.WhitePawns |= mask; break;
                case PieceType.WhiteKnight: setup.WhiteKnights |= mask; break;
                case PieceType.WhiteBishop: setup.WhiteBishops |= mask; break;
                case PieceType.WhiteRook: setup.WhiteRooks |= mask; break;
                case PieceType.WhiteQueen: setup.WhiteQueens |= mask; break;
                case PieceType.WhiteKing: setup.WhiteKing |= mask; break;
                case PieceType.BlackPawn: setup.BlackPawns |= mask; break;
                case PieceType.BlackKnight: setup.BlackKnights |= mask; break;
                case PieceType.BlackBishop: setup.BlackBishops |= mask; break;
                case PieceType.BlackRook: setup.BlackRooks |= mask; break;
                case PieceType.BlackQueen: setup.BlackQueens |= mask; break;
                case PieceType.BlackKing: setup.BlackKing |= mask; break;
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
        if (value.IsEmpty)
        {
            return false;
        }

        foreach (var letter in value)
        {
            if (!TryResolveCastlingRook(letter, setup, out var right, out var rook) || setup.CastlingRights.Contains(right))
            {
                return false;
            }

            setup.CastlingRights |= right;
            switch (right)
            {
                case CastlingRights.WhiteKingside: setup.WhiteKingsideRook = rook; break;
                case CastlingRights.WhiteQueenside: setup.WhiteQueensideRook = rook; break;
                case CastlingRights.BlackKingside: setup.BlackKingsideRook = rook; break;
                case CastlingRights.BlackQueenside: setup.BlackQueensideRook = rook; break;
            }
        }

        return true;
    }

    private static bool TryResolveCastlingRook(char letter, PositionSetup setup, out CastlingRights right, out Square rook)
    {
        var isWhite = char.IsAsciiLetterUpper(letter);
        var backRank = isWhite ? 0 : 7;
        var pieces = setup.Pieces;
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
                rook = FindOutermostRook(pieces[color, PieceKind.Rook], king, kingside);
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

    internal static Square FindOutermostRook(Bitboard rooks, Square king, bool kingside)
    {
        var corner = SquareExtensions.FromRankFile(king.GetRank(), kingside ? 7 : 0);
        var towardKing = kingside ? -1 : 1;
        for (var square = corner; square != king; square += towardKing)
        {
            if (rooks.Intersects(square))
            {
                return square;
            }
        }

        return corner;
    }

    private static bool TryParseEnPassantTarget(ReadOnlySpan<char> value, PositionSetup setup)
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
