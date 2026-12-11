using System.Runtime.CompilerServices;

namespace ChessLite;

/// <summary>
/// Specifies a player's color.
/// </summary>
public enum PlayerColor
{
    /// <summary>The player with the white pieces.</summary>
    White,

    /// <summary>The player with the black pieces.</summary>
    Black,
}

/// <summary>
/// Provides extension methods for <see cref="PlayerColor"/>.
/// </summary>
public static class PlayerColorExtensions
{
    extension(PlayerColor color)
    {
        /// <summary>
        /// Gets the other player's color.
        /// </summary>
        /// <returns><see cref="PlayerColor.Black"/> for White, and <see cref="PlayerColor.White"/> for Black.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public PlayerColor Opponent() => (PlayerColor)((int)color ^ 1);
    }

    extension(PlayerColor)
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static PlayerColor FromIsWhite(bool isWhite) => isWhite ? PlayerColor.White : PlayerColor.Black;
    }
}
