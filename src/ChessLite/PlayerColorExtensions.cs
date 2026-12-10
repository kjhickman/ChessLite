using System.Runtime.CompilerServices;

namespace ChessLite;

internal static class PlayerColorExtensions
{
    extension(PlayerColor color)
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal PlayerColor Opponent() => (PlayerColor)((int)color ^ 1);
    }

    extension(PlayerColor)
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static PlayerColor FromIsWhite(bool isWhite) => isWhite ? PlayerColor.White : PlayerColor.Black;
    }
}
