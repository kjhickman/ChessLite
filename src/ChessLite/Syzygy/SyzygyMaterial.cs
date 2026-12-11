using ChessLite.State;

namespace ChessLite.Syzygy;

internal sealed class SyzygyMaterial
{
    public const int BlackPieceCode = 8;

    private const string PiecesByStrength = "QRBNP";
    private const int Queen = 0;
    private const int Pawn = 4;
    private const int MaxNonKingPieces = SyzygyEncoding.MaxPieces - 2;
    private const int PawnCode = 1;
    private const int QueenCode = 5;
    private const int KingCode = 6;

    private readonly byte[] _countByPieceCode = new byte[2 * BlackPieceCode];

    private SyzygyMaterial(int[] white, int[] black)
    {
        Span<int> whiteCounts = stackalloc int[PiecesByStrength.Length];
        Span<int> blackCounts = stackalloc int[PiecesByStrength.Length];
        whiteCounts.Clear();
        blackCounts.Clear();
        foreach (var piece in white)
        {
            whiteCounts[piece]++;
        }

        foreach (var piece in black)
        {
            blackCounts[piece]++;
        }

        Name = NameOf(white, black);
        Key = KeyOf(whiteCounts, blackCounts);
        MirroredKey = KeyOf(blackCounts, whiteCounts);
        PieceCount = 2 + white.Length + black.Length;

        var uniquePieces = 2;
        _countByPieceCode[KingCode] = 1;
        _countByPieceCode[KingCode | BlackPieceCode] = 1;
        for (var piece = Queen; piece <= Pawn; piece++)
        {
            uniquePieces += (whiteCounts[piece] == 1 ? 1 : 0) + (blackCounts[piece] == 1 ? 1 : 0);
            _countByPieceCode[QueenCode - piece] = (byte)whiteCounts[piece];
            _countByPieceCode[(QueenCode - piece) | BlackPieceCode] = (byte)blackCounts[piece];
        }

        OnlyKingsAreUnique = uniquePieces == 2;

        var whitePawns = whiteCounts[Pawn];
        var blackPawns = blackCounts[Pawn];
        HasPawns = whitePawns + blackPawns > 0;
        var blackPawnsLead = blackPawns > 0 && (whitePawns == 0 || whitePawns > blackPawns);
        LeadingPawns = blackPawnsLead ? blackPawns : whitePawns;
        OtherPawns = blackPawnsLead ? whitePawns : blackPawns;
    }

    public string Name { get; }

    public ulong Key { get; }

    public ulong MirroredKey { get; }

    public bool IsSymmetric => Key == MirroredKey;

    public int PieceCount { get; }

    public bool HasPawns { get; }

    public bool OnlyKingsAreUnique { get; }

    public int LeadingPawns { get; }

    public int OtherPawns { get; }

    private static ReadOnlySpan<ulong> WhiteKeys =>
    [
        11811845319353239651UL,
        10979190538029446137UL,
        12311744257139811149UL,
        15202887380319082783UL,
        17008651141875982339UL,
    ];

    private static ReadOnlySpan<ulong> BlackKeys =>
    [
        15484752644942473553UL,
        18264461213049635989UL,
        15394650811035483107UL,
        13469005675588064321UL,
        11695583624105689831UL,
    ];

    public int CountOf(int pieceCode) => _countByPieceCode[pieceCode];

    public bool IsLeadingPawn(int pieceCode) => (pieceCode & ~BlackPieceCode) == PawnCode && CountOf(pieceCode) == LeadingPawns;

    public static ulong KeyOf(Position position)
    {
        return KeyOf(
            [position.WhiteQueens.Count(), position.WhiteRooks.Count(), position.WhiteBishops.Count(), position.WhiteKnights.Count(), position.WhitePawns.Count()],
            [position.BlackQueens.Count(), position.BlackRooks.Count(), position.BlackBishops.Count(), position.BlackKnights.Count(), position.BlackPawns.Count()]);
    }

    public static IEnumerable<SyzygyMaterial> AllTables()
    {
        var pieceListsByCount = SortedPieceListsByCount();
        for (var whiteCount = 1; whiteCount <= MaxNonKingPieces; whiteCount++)
        {
            var maxBlackCount = Math.Min(whiteCount, MaxNonKingPieces - whiteCount);
            for (var blackCount = 0; blackCount <= maxBlackCount; blackCount++)
            {
                foreach (var white in pieceListsByCount[whiteCount])
                {
                    foreach (var black in pieceListsByCount[blackCount])
                    {
                        if (whiteCount > blackCount || white.AsSpan().SequenceCompareTo(black) <= 0)
                        {
                            yield return new SyzygyMaterial(white, black);
                        }
                    }
                }
            }
        }
    }

    private static List<int[]>[] SortedPieceListsByCount()
    {
        var listsByCount = new List<int[]>[MaxNonKingPieces + 1];
        listsByCount[0] = [[]];
        for (var count = 1; count <= MaxNonKingPieces; count++)
        {
            List<int[]> lists = [];
            foreach (var shorter in listsByCount[count - 1])
            {
                for (var piece = count == 1 ? Queen : shorter[^1]; piece <= Pawn; piece++)
                {
                    lists.Add([.. shorter, piece]);
                }
            }

            listsByCount[count] = lists;
        }

        return listsByCount;
    }

    private static string NameOf(int[] white, int[] black)
    {
        Span<char> name = stackalloc char[white.Length + black.Length + 3];
        var length = 0;
        name[length++] = 'K';
        foreach (var piece in white)
        {
            name[length++] = PiecesByStrength[piece];
        }

        name[length++] = 'v';
        name[length++] = 'K';
        foreach (var piece in black)
        {
            name[length++] = PiecesByStrength[piece];
        }

        return new string(name);
    }

    private static ulong KeyOf(ReadOnlySpan<int> whiteCounts, ReadOnlySpan<int> blackCounts)
    {
        ulong key = 0;
        for (var piece = Queen; piece <= Pawn; piece++)
        {
            key += (ulong)whiteCounts[piece] * WhiteKeys[piece] + (ulong)blackCounts[piece] * BlackKeys[piece];
        }

        return key;
    }
}
