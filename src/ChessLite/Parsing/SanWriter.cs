using System.Buffers;
using ChessLite.Movement;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class SanWriter
{
    internal const int MaxLength = 7;
    private const int MaxStackallocLineLength = 1024;

    [ThreadStatic]
    private static Position? t_scratch;

    internal static string Format(Position position, Move move)
    {
        Span<char> san = stackalloc char[MaxLength];
        var length = WriteMove(position, move, san);
        if (AttackGeneration.GivesCheck(position, move))
        {
            var afterMove = CopyToScratch(position);
            MoveExecutor.MakeMove(afterMove, move);
            san[length++] = GetCheckSuffix(afterMove);
        }

        return new string(san[..length]);
    }

    internal static string FormatLine(Position from, ReadOnlySpan<Move> moves)
    {
        if (moves.IsEmpty)
        {
            return string.Empty;
        }

        var capacity = moves.Length * (MovetextToken.MaxLength + 1);
        char[]? rented = null;
        Span<char> line = capacity <= MaxStackallocLineLength
            ? stackalloc char[capacity]
            : rented = ArrayPool<char>.Shared.Rent(capacity);
        try
        {
            var position = CopyToScratch(from);
            var length = MovetextToken.Write(position, moves[0], numberBlackMove: true, line);
            foreach (var move in moves[1..])
            {
                line[length++] = ' ';
                length += MovetextToken.Write(position, move, numberBlackMove: false, line[length..]);
            }

            return new string(line[..length]);
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<char>.Shared.Return(rented);
            }
        }
    }

    internal static int WriteMove(Position position, Move move, Span<char> destination)
    {
        switch (move.SpecialMoveType)
        {
            case SpecialMoveType.ShortCastle:
                "O-O".CopyTo(destination);
                return 3;
            case SpecialMoveType.LongCastle:
                "O-O-O".CopyTo(destination);
                return 5;
        }

        var length = 0;
        if (move.PieceType is not (PieceType.WhitePawn or PieceType.BlackPawn))
        {
            destination[length++] = Notation.GetSanPieceLetter(move.PieceType);
            length += WriteDisambiguation(position, move, destination[length..]);
        }
        else if (move.IsCapture)
        {
            destination[length++] = Notation.GetFileLetter(move.From.GetFile());
        }

        if (move.IsCapture)
        {
            destination[length++] = 'x';
        }

        length += Notation.WriteSquare(move.To, destination[length..]);
        if (move.PromotedPieceType != PromotedPieceType.None)
        {
            destination[length++] = '=';
            destination[length++] = Notation.GetPromotionLetter(move.PromotedPieceType, lowercase: false);
        }

        return length;
    }

    internal static char GetCheckSuffix(Position checkedPosition)
    {
        return MoveGeneration.HasLegalMove(checkedPosition) ? '+' : '#';
    }

    private static Position CopyToScratch(Position source)
    {
        var scratch = t_scratch ??= new Position(initializeStartingPosition: false);
        scratch.CopyFrom(source);
        return scratch;
    }

    private static int WriteDisambiguation(Position position, Move move, Span<char> destination)
    {
        var others = OtherLegalOrigins(position, move);
        if (others.IsEmpty())
        {
            return 0;
        }

        var file = move.From.GetFile();
        var rank = move.From.GetRank();
        var sharesFile = others.Intersects(Constants.FileA << file);
        var sharesRank = others.Intersects(Bitboard.GetRankMask(rank));
        var length = 0;
        if (!sharesFile || sharesRank)
        {
            destination[length++] = Notation.GetFileLetter(file);
        }

        if (sharesFile)
        {
            destination[length++] = Notation.GetRankDigit(rank);
        }

        return length;
    }

    private static Bitboard OtherLegalOrigins(Position position, Move move)
    {
        var candidates = SanParser.CandidateOrigins(position, move.PieceType, move.To, move.IsCapture, ~Bitboard.Mask(move.From));
        Bitboard others = 0;
        while (candidates.IsNotEmpty())
        {
            var origin = candidates.GetFirstSquare();
            if (MoveGeneration.TryGetLegalMove(position, origin, move.To, PromotedPieceType.None, out _))
            {
                others |= Bitboard.Mask(origin);
            }

            candidates &= candidates - 1;
        }

        return others;
    }
}
