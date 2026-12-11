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

    private const ulong DeterministicSeed = 0x1F2E3D4C5B6A7988UL;

    static Zobrist()
    {
        var rng = DeterministicSeed;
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
        for (var piece = PieceType.WhitePawn; piece <= PieceType.BlackKing; piece++)
        {
            AddPieceHash(ref hash, pos.GetPieceBitboard(piece), piece);
        }

        hash ^= pos.CastlingLayout.GetCastlingKey(pos.CastlingRights);
        if (pos.EnPassantTarget != Square.None && LegalityChecker.HasLegalEnPassant(pos))
            hash ^= EnPassantKeys[(int)pos.EnPassantTarget];
        if (pos.SideToMove == PlayerColor.Black)
            hash ^= SideKey;
        return hash;
    }

    internal static ulong ComputePawnKey(Position pos)
    {
        ulong key = 0;
        AddPieceHash(ref key, pos.WhitePawns, PieceType.WhitePawn);
        AddPieceHash(ref key, pos.BlackPawns, PieceType.BlackPawn);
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

    private static void AddPieceHash(ref ulong hash, Bitboard board, PieceType pieceType)
    {
        while (board != 0)
        {
            hash ^= GetPieceKey(pieceType, board.GetFirstSquare());
            board &= board - 1;
        }
    }
}
