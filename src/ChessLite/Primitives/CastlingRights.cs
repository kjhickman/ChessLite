using System.Runtime.CompilerServices;

namespace ChessLite;

/// <summary>
/// Represents the castling rights available in a chess position.
/// </summary>
[Flags]
public enum CastlingRights : byte
{
    /// <summary>No castling rights available.</summary>
    None = 0,

    /// <summary>White can castle kingside (O-O).</summary>
    WhiteKingside = 1,

    /// <summary>White can castle queenside (O-O-O).</summary>
    WhiteQueenside = 2,

    /// <summary>Black can castle kingside (O-O).</summary>
    BlackKingside = 4,

    /// <summary>Black can castle queenside (O-O-O).</summary>
    BlackQueenside = 8,
}

/// <summary>
/// Provides extension methods for <see cref="CastlingRights"/>.
/// </summary>
public static class CastlingRightsExtensions
{
    extension(CastlingRights rights)
    {
        /// <summary>
        /// Determines whether the current castling rights include any of the specified rights.
        /// </summary>
        /// <param name="other">The castling rights to check for.</param>
        /// <returns>
        /// <c>true</c> if at least one of the specified rights is present; otherwise, <c>false</c>. For example,
        /// <c>ContainsAny(CastlingRights.WhiteKingside | CastlingRights.WhiteQueenside)</c> is <c>true</c> when White
        /// can castle on either side. Use <see cref="Enum.HasFlag(Enum)"/> to require every specified right.
        /// </returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool ContainsAny(CastlingRights other) => (rights & other) != CastlingRights.None;

        /// <summary>
        /// Returns a new <see cref="CastlingRights"/> value with the specified rights removed.
        /// </summary>
        /// <param name="other">The castling rights to remove.</param>
        /// <returns>The castling rights with the specified rights cleared.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public CastlingRights Remove(CastlingRights other) => rights & ~other;
    }
}
