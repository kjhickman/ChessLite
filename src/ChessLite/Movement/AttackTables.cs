using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ChessLite.Primitives;

namespace ChessLite.Movement;

internal static class AttackTables
{
    internal static readonly Bitboard[] KnightAttacks = new Bitboard[64];
    internal static readonly Bitboard[] KingAttacks = new Bitboard[64];
    private static readonly Bitboard[] PawnAttacks = new Bitboard[2 * 64];

    private static readonly Bitboard[] RayBetween = new Bitboard[64 * 64];
    private static readonly Bitboard[] Line = new Bitboard[64 * 64];

    static AttackTables()
    {
        InitializeKnightAttacks();
        InitializeKingAttacks();
        InitializePawnAttacks();
        InitializeRayBetween();
        InitializeLine();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Bitboard GetPawnAttacks(Square square, PlayerColor color) =>
        Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(PawnAttacks), PawnAttacksIndex(square, color));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int PawnAttacksIndex(Square square, PlayerColor color) => (((int)color & 1) << 6) | ((int)square & 63);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Bitboard GetKnightAttacks(Square square) =>
        Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(KnightAttacks), (int)square & 63);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Bitboard GetKingAttacks(Square square) =>
        Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(KingAttacks), (int)square & 63);

    /// <summary>
    /// Gets the squares strictly between two aligned squares.
    /// Empty when the squares do not share a rank, file, or diagonal.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Bitboard GetRayBetween(Square from, Square to) =>
        Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(RayBetween), SquarePairIndex(from, to));

    /// <summary>
    /// Gets the full line through two aligned squares, edge to edge.
    /// Empty when the squares do not share a rank, file, or diagonal.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Bitboard GetLine(Square a, Square b) =>
        Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(Line), SquarePairIndex(a, b));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int SquarePairIndex(Square a, Square b) => (((int)a & 63) << 6) | ((int)b & 63);

    private static void InitializeLine()
    {
        for (var a = 0; a < 64; a++)
        {
            for (var b = 0; b < 64; b++)
            {
                if (a == b)
                {
                    continue;
                }

                var square = (Square)a;
                var target = Bitboard.Mask((Square)b);
                var diagonal = MagicBitboards.GetBishopAttacks(square, 0);
                var orthogonal = MagicBitboards.GetRookAttacks(square, 0);
                if (diagonal.Intersects(target))
                {
                    Line[a * 64 + b] = (diagonal & MagicBitboards.GetBishopAttacks((Square)b, 0)) | Bitboard.Mask(square) | target;
                }
                else if (orthogonal.Intersects(target))
                {
                    Line[a * 64 + b] = (orthogonal & MagicBitboards.GetRookAttacks((Square)b, 0)) | Bitboard.Mask(square) | target;
                }
            }
        }
    }

    private static void InitializeKnightAttacks()
    {
        Span<int> knightOffsets = [17, 15, 10, 6, -6, -10, -15, -17];

        for (var i = 0; i < 64; i++)
        {
            var square = (Square)i;
            Bitboard attacks = 0;
            var fromFile = square.GetFile();
            var fromRank = square.GetRank();

            for (var j = 0; j < knightOffsets.Length; j++)
            {
                var toSquare = square + knightOffsets[j];

                if (!toSquare.IsValid())
                    continue;

                var toFile = toSquare.GetFile();
                var toRank = toSquare.GetRank();

                if (Math.Abs(toFile - fromFile) > 2 || Math.Abs(toRank - fromRank) > 2)
                    continue;

                attacks |= Bitboard.Mask(toSquare);
            }

            KnightAttacks[i] = attacks;
        }
    }

    private static void InitializeKingAttacks()
    {
        for (var i = 0; i < 64; i++)
        {
            var square = (Square)i;
            Bitboard attacks = 0;
            var fromFile = square.GetFile();
            var fromRank = square.GetRank();

            for (var fileOffset = -1; fileOffset <= 1; fileOffset++)
            {
                for (var rankOffset = -1; rankOffset <= 1; rankOffset++)
                {
                    if (fileOffset == 0 && rankOffset == 0)
                        continue;

                    var toFile = fromFile + fileOffset;
                    var toRank = fromRank + rankOffset;

                    if (toFile < 0 || toFile > 7 || toRank < 0 || toRank > 7)
                        continue;

                    var toSquare = (Square)(toRank * 8 + toFile);
                    attacks |= Bitboard.Mask(toSquare);
                }
            }

            KingAttacks[i] = attacks;
        }
    }

    private static void InitializePawnAttacks()
    {
        for (var i = 0; i < 64; i++)
        {
            var square = (Square)i;
            var fromFile = square.GetFile();
            var fromRank = square.GetRank();

            Bitboard whiteAttacks = 0;
            if (fromRank < 7)
            {
                if (fromFile > 0)
                    whiteAttacks |= Bitboard.Mask(square + 7);

                if (fromFile < 7)
                    whiteAttacks |= Bitboard.Mask(square + 9);
            }
            PawnAttacks[PawnAttacksIndex(square, PlayerColor.White)] = whiteAttacks;

            Bitboard blackAttacks = 0;
            if (fromRank > 0)
            {
                if (fromFile > 0)
                    blackAttacks |= Bitboard.Mask(square - 9);

                if (fromFile < 7)
                    blackAttacks |= Bitboard.Mask(square - 7);
            }
            PawnAttacks[PawnAttacksIndex(square, PlayerColor.Black)] = blackAttacks;
        }
    }

    private static void InitializeRayBetween()
    {
        for (var from = 0; from < 64; from++)
        {
            var fromFile = from % 8;
            var fromRank = from / 8;

            for (var to = 0; to < 64; to++)
            {
                if (from == to)
                {
                    continue;
                }

                var toFile = to % 8;
                var toRank = to / 8;
                var fileDelta = toFile - fromFile;
                var rankDelta = toRank - fromRank;

                var isOrthogonal = fileDelta == 0 || rankDelta == 0;
                var isDiagonal = Math.Abs(fileDelta) == Math.Abs(rankDelta);

                if (!isOrthogonal && !isDiagonal)
                {
                    continue;
                }

                var fileStep = fileDelta == 0 ? 0 : fileDelta > 0 ? 1 : -1;
                var rankStep = rankDelta == 0 ? 0 : rankDelta > 0 ? 1 : -1;
                var squareStep = rankStep * 8 + fileStep;

                Bitboard ray = 0;
                var current = from + squareStep;
                while (current != to)
                {
                    ray |= 1UL << current;
                    current += squareStep;
                }

                RayBetween[from * 64 + to] = ray;
            }
        }
    }
}
