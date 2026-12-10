namespace ChessLite;

internal static class Constants
{
    #region Bitboard / Masks

    internal const ulong SecondRank = 0xFF00;
    internal const ulong SeventhRank = 0xFF000000000000;
    internal const ulong FileA = 0x0101010101010101;
    internal const ulong FileH = 0x8080808080808080;

    #endregion

    #region FENs

    internal const string StartingPosition = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    #endregion
}
