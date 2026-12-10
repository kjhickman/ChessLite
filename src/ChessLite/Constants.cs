namespace ChessLite;

internal static class Constants
{
    #region Bitboard / Masks

    internal const ulong Rank1 = 0xFF;
    internal const ulong Rank2 = Rank1 << 8;
    internal const ulong Rank4 = Rank1 << 24;
    internal const ulong Rank5 = Rank1 << 32;
    internal const ulong Rank7 = Rank1 << 48;
    internal const ulong Rank8 = Rank1 << 56;
    internal const ulong FileA = 0x0101010101010101;
    internal const ulong FileH = FileA << 7;
    internal const ulong DarkSquares = 0xAA55AA55AA55AA55;

    #endregion

    #region FENs

    internal const string StartingPosition = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    #endregion
}
