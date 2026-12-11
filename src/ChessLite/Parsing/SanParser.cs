using ChessLite.Movement;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Parsing;

internal enum SanError : byte
{
    None,
    Malformed,
    InvalidSquare,
    InvalidPromotion,
    InvalidDisambiguation,
    PawnMoveWithOrigin,
    PawnCaptureWithoutFile,
    NoLegalMove,
    Ambiguous,
    NoLegalCastle,
}

internal static class SanParser
{
    internal static Move MatchMove(Position position, ReadOnlySpan<char> san, string? paramName = null)
    {
        if (!TryMatch(position, san, out var move, out var error))
        {
            throw new ArgumentException($"SAN '{san}' {Describe(error)}.", paramName);
        }

        return move;
    }

    internal static string Describe(SanError error) => error switch
    {
        SanError.Malformed => "is not a SAN move",
        SanError.InvalidSquare => "has no valid destination square",
        SanError.InvalidPromotion => "has an invalid promotion",
        SanError.InvalidDisambiguation => "has an invalid origin file, rank, or square",
        SanError.PawnMoveWithOrigin => "gives an origin for a pawn move that is not a capture",
        SanError.PawnCaptureWithoutFile => "is a pawn capture without the pawn's file",
        SanError.NoLegalMove => "matches no legal move",
        SanError.Ambiguous => "matches more than one legal move",
        SanError.NoLegalCastle => "is not a legal castle",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, null),
    };

    internal static bool TryMatch(Position position, ReadOnlySpan<char> san, out Move move, out SanError error)
    {
        var trimmed = TrimAnnotations(san);
        if (trimmed.IsEmpty)
        {
            return Fail(SanError.Malformed, out move, out error);
        }

        if (trimmed[0] is 'O' or '0' && TryParseCastle(trimmed, out var castleType))
        {
            return TryMatchCastle(position, castleType, out move, out error);
        }

        var promotion = PromotedPieceType.None;
        var promotionIndex = trimmed.IndexOf('=');
        if (promotionIndex >= 0)
        {
            if (promotionIndex + 1 >= trimmed.Length
                || !Notation.TryParsePromotion(trimmed[promotionIndex + 1], lowercase: false, out promotion))
            {
                return Fail(SanError.InvalidPromotion, out move, out error);
            }

            trimmed = trimmed[..promotionIndex];
        }

        var isCapture = trimmed.IndexOf('x') >= 0;
        Span<char> cleanedBuffer = stackalloc char[trimmed.Length];
        var cleanedLength = 0;
        foreach (var ch in trimmed)
        {
            if (ch != 'x')
            {
                cleanedBuffer[cleanedLength++] = ch;
            }
        }

        var cleaned = cleanedBuffer[..cleanedLength];
        if (cleaned.Length < 2)
        {
            return Fail(SanError.Malformed, out move, out error);
        }

        var startIndex = 0;
        if (Notation.TryParseSanPiece(cleaned[0], position.WhiteToMove, out var pieceType))
        {
            startIndex = 1;
        }
        else
        {
            pieceType = position.WhiteToMove ? PieceType.WhitePawn : PieceType.BlackPawn;
        }

        if (!Notation.TryParseSquare(cleaned[^2..], out var destination))
        {
            return Fail(SanError.InvalidSquare, out move, out error);
        }

        var disambiguation = cleaned.Slice(startIndex, cleaned.Length - startIndex - 2);
        if (!TryParseOrigins(disambiguation, out var origins))
        {
            return Fail(SanError.InvalidDisambiguation, out move, out error);
        }

        var isPawn = pieceType == (position.WhiteToMove ? PieceType.WhitePawn : PieceType.BlackPawn);
        if (promotion != PromotedPieceType.None && !isPawn)
        {
            return Fail(SanError.InvalidPromotion, out move, out error);
        }

        if (isPawn && !isCapture && disambiguation.Length > 0)
        {
            return Fail(SanError.PawnMoveWithOrigin, out move, out error);
        }

        if (isPawn && isCapture && disambiguation.Length == 0)
        {
            return Fail(SanError.PawnCaptureWithoutFile, out move, out error);
        }

        var candidates = CandidateOrigins(position, pieceType, destination, isCapture, origins);
        var matches = 0;
        var matchedMove = Move.NullMove;
        while (candidates.IsNotEmpty())
        {
            if (MoveGeneration.TryGetLegalMove(position, candidates.GetFirstSquare(), destination, promotion, out var candidate)
                && candidate.IsCapture == isCapture)
            {
                matchedMove = candidate;
                matches++;
            }

            candidates &= candidates - 1;
        }

        if (matches != 1)
        {
            return Fail(matches == 0 ? SanError.NoLegalMove : SanError.Ambiguous, out move, out error);
        }

        move = matchedMove;
        error = SanError.None;
        return true;
    }

    internal static Bitboard CandidateOrigins(Position position, PieceType pieceType, Square destination, bool isCapture, Bitboard origins)
    {
        var pieces = position.GetPieceBitboard(pieceType) & origins;
        if ((pieces & (pieces - 1)).IsEmpty())
        {
            return pieces;
        }

        return pieceType switch
        {
            PieceType.WhitePawn => pieces & PawnOrigins(destination, isWhite: true, isCapture),
            PieceType.BlackPawn => pieces & PawnOrigins(destination, isWhite: false, isCapture),
            PieceType.WhiteKnight or PieceType.BlackKnight => pieces & AttackTables.KnightAttacks[(int)destination],
            PieceType.WhiteBishop or PieceType.BlackBishop => pieces & MagicBitboards.GetBishopAttacks(destination, position.AllPieces),
            PieceType.WhiteRook or PieceType.BlackRook => pieces & MagicBitboards.GetRookAttacks(destination, position.AllPieces),
            PieceType.WhiteQueen or PieceType.BlackQueen => pieces & MagicBitboards.GetQueenAttacks(destination, position.AllPieces),
            _ => pieces,
        };
    }

    private static Bitboard PawnOrigins(Square destination, bool isWhite, bool isCapture)
    {
        if (isCapture)
        {
            return AttackTables.GetPawnAttacks(destination, PlayerColor.FromIsWhite(!isWhite));
        }

        ulong target = Bitboard.Mask(destination);
        return isWhite ? (target >> 8) | (target >> 16) : (target << 8) | (target << 16);
    }

    internal static ReadOnlySpan<char> TrimAnnotations(ReadOnlySpan<char> token)
    {
        while (!token.IsEmpty)
        {
            var last = token[^1];
            if (last is '+' or '#' or '!' or '?')
            {
                token = token[..^1];
                continue;
            }

            break;
        }

        return token;
    }

    private static bool Fail(SanError reason, out Move move, out SanError error)
    {
        move = Move.NullMove;
        error = reason;
        return false;
    }

    private static bool TryParseOrigins(ReadOnlySpan<char> disambiguation, out Bitboard origins)
    {
        origins = ulong.MaxValue;
        switch (disambiguation.Length)
        {
            case 0:
                return true;
            case 1 when Notation.TryParseFile(disambiguation[0], out var file):
                origins = Constants.FileA << file;
                return true;
            case 1 when Notation.TryParseRank(disambiguation[0], out var rank):
                origins = Bitboard.GetRankMask(rank);
                return true;
            case 2 when Notation.TryParseSquare(disambiguation, out var origin):
                origins = Bitboard.Mask(origin);
                return true;
            default:
                return false;
        }
    }

    private static bool TryParseCastle(ReadOnlySpan<char> san, out SpecialMoveType castleType)
    {
        if (san.Equals("O-O", StringComparison.Ordinal) || san.Equals("0-0", StringComparison.Ordinal))
        {
            castleType = SpecialMoveType.ShortCastle;
            return true;
        }

        if (san.Equals("O-O-O", StringComparison.Ordinal) || san.Equals("0-0-0", StringComparison.Ordinal))
        {
            castleType = SpecialMoveType.LongCastle;
            return true;
        }

        castleType = SpecialMoveType.None;
        return false;
    }

    private static bool TryMatchCastle(Position position, SpecialMoveType castleType, out Move move, out SanError error)
    {
        var right = castleType == SpecialMoveType.ShortCastle
            ? (position.WhiteToMove ? CastlingRights.WhiteKingside : CastlingRights.BlackKingside)
            : (position.WhiteToMove ? CastlingRights.WhiteQueenside : CastlingRights.BlackQueenside);
        if (position.CastlingRights.Contains(right)
            && MoveGeneration.TryGetLegalCastle(position, position.CastlingLayout.GetCastlePath(right).Castle, out move))
        {
            error = SanError.None;
            return true;
        }

        return Fail(SanError.NoLegalCastle, out move, out error);
    }
}
