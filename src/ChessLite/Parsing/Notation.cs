using System.Runtime.CompilerServices;
using ChessLite.Primitives;

namespace ChessLite.Parsing;

internal static class Notation
{
    private const int SquareLength = 2;

    private const string PieceLetters = "PNBRQKpnbrqk";
    private const int BlackOffset = PieceType.BlackPawn - PieceType.WhitePawn;

    private static readonly PieceType[] PieceByLetter = CreatePieceByLetter();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static char GetPieceLetter(PieceType piece) => PieceLetters[(int)piece - 1];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryParsePiece(char letter, out PieceType piece)
    {
        var pieces = PieceByLetter;
        piece = letter < pieces.Length ? pieces[letter] : PieceType.None;
        return piece != PieceType.None;
    }

    internal static char GetSanPieceLetter(PieceType piece) => char.ToUpperInvariant(GetPieceLetter(piece));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryParseSanPiece(char letter, bool isWhite, out PieceType piece)
    {
        if (!TryParsePiece(letter, out piece) || piece is not (>= PieceType.WhiteKnight and <= PieceType.WhiteKing))
        {
            piece = PieceType.None;
            return false;
        }

        if (!isWhite)
        {
            piece += BlackOffset;
        }

        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static char GetPromotionLetter(PromotedPieceType promotion, bool lowercase) =>
        GetPieceLetter((PieceType)promotion + (lowercase ? BlackOffset : 0));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryParsePromotion(char letter, bool lowercase, out PromotedPieceType promotion)
    {
        var caseOffset = lowercase ? BlackOffset : 0;
        if (!TryParsePiece(letter, out var piece)
            || piece - caseOffset is not (>= PieceType.WhiteKnight and <= PieceType.WhiteQueen))
        {
            promotion = PromotedPieceType.None;
            return false;
        }

        promotion = (PromotedPieceType)(piece - caseOffset);
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryParseFile(char letter, out int file)
    {
        file = letter - 'a';
        return (uint)file < 8;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryParseRank(char digit, out int rank)
    {
        rank = digit - '1';
        return (uint)rank < 8;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool TryParseSquare(char fileLetter, char rankDigit, out Square square)
    {
        if (!TryParseFile(fileLetter, out var file) || !TryParseRank(rankDigit, out var rank))
        {
            square = Square.None;
            return false;
        }

        square = SquareExtensions.FromRankFile(rank, file);
        return true;
    }

    internal static bool TryParseSquare(ReadOnlySpan<char> text, out Square square)
    {
        if (text.Length != SquareLength)
        {
            square = Square.None;
            return false;
        }

        return TryParseSquare(text[0], text[1], out square);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static char GetFileLetter(int file) => (char)('a' + file);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static char GetRankDigit(int rank) => (char)('1' + rank);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int WriteSquare(Square square, Span<char> destination)
    {
        destination[0] = GetFileLetter(square.GetFile());
        destination[1] = GetRankDigit(square.GetRank());
        return SquareLength;
    }

    private static PieceType[] CreatePieceByLetter()
    {
        var pieces = new PieceType[128];
        for (var index = 0; index < PieceLetters.Length; index++)
        {
            pieces[PieceLetters[index]] = (PieceType)(index + 1);
        }

        return pieces;
    }
}
