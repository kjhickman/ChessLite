using System.Numerics;
using System.Runtime.CompilerServices;
using ChessLite.Movement;
using ChessLite.Primitives;

namespace ChessLite.State;

internal static class Zobrist
{
    private static readonly ulong[] PieceKeys = new ulong[12 * 64];
    private static readonly ulong[] CastlingKeys = new ulong[16];
    private static readonly ulong[] EnPassantKeys = new ulong[64];
    private static readonly ulong SideKey;
    private static readonly ulong[] CastlingRookFileKeys = new ulong[4 * 8];

    // Fixed seed so keys, and therefore hashes, are identical in every process.
    private const ulong Seed = 0x1F2E3D4C5B6A7988UL;

    static Zobrist()
    {
        var rng = Seed;
        for (var piece = 0; piece < 12; piece++)
        {
            for (var square = 0; square < 64; square++)
            {
                PieceKeys[piece * 64 + square] = SplitMix64(ref rng);
            }
        }

        for (var i = 0; i < 16; i++)
            CastlingKeys[i] = SplitMix64(ref rng);

        for (var square = 0; square < 64; square++)
            EnPassantKeys[square] = SplitMix64(ref rng);

        SideKey = SplitMix64(ref rng);

        for (var i = 0; i < CastlingRookFileKeys.Length; i++)
            CastlingRookFileKeys[i] = SplitMix64(ref rng);
    }

    private static ulong SplitMix64(ref ulong state)
    {
        var z = state += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    internal static ulong ComputeHash(Position pos)
    {
        ulong hash = 0;
        AddPieceHash(ref hash, pos.WhitePawns,   0);
        AddPieceHash(ref hash, pos.WhiteKnights,  1);
        AddPieceHash(ref hash, pos.WhiteBishops,  2);
        AddPieceHash(ref hash, pos.WhiteRooks,    3);
        AddPieceHash(ref hash, pos.WhiteQueens,   4);
        AddPieceHash(ref hash, pos.WhiteKing,     5);
        AddPieceHash(ref hash, pos.BlackPawns,    6);
        AddPieceHash(ref hash, pos.BlackKnights,  7);
        AddPieceHash(ref hash, pos.BlackBishops,  8);
        AddPieceHash(ref hash, pos.BlackRooks,    9);
        AddPieceHash(ref hash, pos.BlackQueens,   10);
        AddPieceHash(ref hash, pos.BlackKing,     11);

        hash ^= pos.CastlingLayout.GetCastlingKey(pos.CastlingRights);
        if (pos.EnPassantTarget != Square.None && LegalityChecker.HasLegalEnPassant(pos))
            hash ^= EnPassantKeys[(int)pos.EnPassantTarget];
        if (!pos.WhiteToMove)
            hash ^= SideKey;
        return hash;
    }

    internal static ulong ComputePawnKey(Position pos)
    {
        ulong key = 0;
        AddPieceHash(ref key, pos.WhitePawns, 0);
        AddPieceHash(ref key, pos.BlackPawns, 6);
        return key;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ulong GetPieceKey(PieceType pieceType, Square square)
    {
        return PieceKeys[((int)pieceType - 1) * 64 + (int)square];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ulong GetCastlingKey(CastlingRights castlingRights)
    {
        return CastlingKeys[(byte)castlingRights];
    }

    internal static ulong GetCastlingRookFileKey(int right, int file)
    {
        return CastlingRookFileKeys[right * 8 + file];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ulong GetEnPassantKey(Square square)
    {
        return EnPassantKeys[(int)square];
    }

    internal static ulong SideToMoveKey => SideKey;

    private static void AddPieceHash(ref ulong hash, Bitboard board, int pieceIndex)
    {
        while (board != 0)
        {
            var square = BitOperations.TrailingZeroCount(board);
            hash ^= PieceKeys[pieceIndex * 64 + square];
            board &= board - 1;
        }
    }
}
