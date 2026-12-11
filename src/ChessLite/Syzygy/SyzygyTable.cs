using System.Buffers.Binary;
using System.Numerics;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Syzygy;

internal abstract unsafe class SyzygyTable : IDisposable
{
    private const int PawnFiles = 4;
    private const int MagicSize = 4;
    private const int LayoutOffset = MagicSize + 1;
    private const int SplitFlag = 1;
    private const int HasPawnsFlag = 2;
    private const int ChecksumSize = 16;
    private const int DataAlignment = 64;

    private readonly MappedFile _file;

    protected SyzygyTable(MappedFile file, SyzygyMaterial material, uint magic)
    {
        _file = file;
        Material = material;
        Require(LayoutOffset);
        var layoutFlags = file.Start[MagicSize];
        if (BinaryPrimitives.ReadUInt32LittleEndian(Bytes(0, MagicSize)) != magic
            || ((layoutFlags & HasPawnsFlag) != 0) != material.HasPawns
            || ((layoutFlags & SplitFlag) != 0) == material.IsSymmetric)
        {
            throw new InvalidDataException($"Corrupted tablebase file for {material.Name}.");
        }
    }

    protected SyzygyMaterial Material { get; }

    private static ReadOnlySpan<byte> PieceTypeByCode =>
    [
        (byte)PieceType.None,
        (byte)PieceType.WhitePawn,
        (byte)PieceType.WhiteKnight,
        (byte)PieceType.WhiteBishop,
        (byte)PieceType.WhiteRook,
        (byte)PieceType.WhiteQueen,
        (byte)PieceType.WhiteKing,
        (byte)PieceType.None,
        (byte)PieceType.None,
        (byte)PieceType.BlackPawn,
        (byte)PieceType.BlackKnight,
        (byte)PieceType.BlackBishop,
        (byte)PieceType.BlackRook,
        (byte)PieceType.BlackQueen,
        (byte)PieceType.BlackKing,
        (byte)PieceType.None,
    ];

    protected int FileCount => Material.HasPawns ? PawnFiles : 1;

    private int EncodingHeaderSize => Material.PieceCount + 1 + (Material.HasPawns && Material.OtherPawns > 0 ? 1 : 0);

    public void Dispose() => _file.Dispose();

    protected static T Open<T>(string path, Func<MappedFile, T> read)
        where T : SyzygyTable
    {
        var file = new MappedFile(path);
        try
        {
            return read(file);
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }

    protected long[] ReadEncodings(SyzygyEncoding[] encodings, int sides, out long offset)
    {
        var sizes = new long[encodings.Length];
        offset = LayoutOffset;
        for (var file = 0; file < FileCount; file++)
        {
            Require(offset + EncodingHeaderSize);
            for (var side = 0; side < sides; side++)
            {
                var index = file + FileCount * side;
                encodings[index] = new SyzygyEncoding(Bytes(offset, EncodingHeaderSize), shift: 4 * side, file, Material, out sizes[index]);
                if (Material.HasPawns && encodings[index].Pieces[0] != encodings[0].Pieces[0])
                {
                    throw new InvalidDataException($"Corrupted tablebase leading pawn for {Material.Name}.");
                }
            }

            offset += EncodingHeaderSize;
        }

        offset += offset & 1;
        return sizes;
    }

    protected PairsHeader[] ReadPairsHeaders(long[] tableSizes, int sides, bool isWdl, ref long offset)
    {
        var headers = new PairsHeader[tableSizes.Length];
        foreach (var index in LayoutOrder(sides))
        {
            headers[index] = PairsHeader.Read(_file, ref offset, tableSizes[index], isWdl);
        }

        return headers;
    }

    protected PairsData[] PlacePairs(PairsHeader[] headers, int sides, long offset)
    {
        var indexTable = offset;
        var sizeTable = checked(indexTable + headers.Sum(header => header.IndexTableSize));
        var data = checked(sizeTable + headers.Sum(header => header.SizeTableSize));
        var pairs = new PairsData[headers.Length];
        foreach (var index in LayoutOrder(sides))
        {
            var header = headers[index];
            data = checked(data + DataAlignment - 1) & ~(DataAlignment - 1L);
            pairs[index] = new PairsData(header, _file.Start + indexTable, _file.Start + sizeTable, _file.Start + data);
            indexTable += header.IndexTableSize;
            sizeTable += header.SizeTableSize;
            data = checked(data + header.DataSize);
        }

        Require(checked(data + ChecksumSize));
        return pairs;
    }

    private int[] LayoutOrder(int sides)
    {
        var order = new int[FileCount * sides];
        for (var file = 0; file < FileCount; file++)
        {
            for (var side = 0; side < sides; side++)
            {
                order[file * sides + side] = file + FileCount * side;
            }
        }

        return order;
    }

    protected void Require(long endOffset)
    {
        if (endOffset < 0 || endOffset > _file.Length)
        {
            throw new InvalidDataException($"Truncated tablebase file for {Material.Name}.");
        }
    }

    protected ReadOnlySpan<byte> Bytes(long offset, int length) => new(_file.Start + offset, length);

    protected void Orient(Position position, ulong key, out bool flip, out bool blackSide)
    {
        if (Material.IsSymmetric)
        {
            flip = position.SideToMove == PlayerColor.Black;
            blackSide = false;
        }
        else
        {
            flip = key != Material.Key;
            blackSide = (position.SideToMove == PlayerColor.White) == flip;
        }
    }

    protected int FillLeadingPawns(Position position, SyzygyEncoding encoding, bool flip, Span<int> squares)
    {
        return FillSquares(position, encoding, flip, flip ? SyzygyEncoding.RankMirror : 0, squares, 0);
    }

    protected void FillRemainingSquares(Position position, SyzygyEncoding encoding, bool flip, Span<int> squares, int filled)
    {
        var mirror = Material.HasPawns && flip ? SyzygyEncoding.RankMirror : 0;
        while (filled < Material.PieceCount)
        {
            filled = FillSquares(position, encoding, flip, mirror, squares, filled);
        }
    }

    private static int FillSquares(Position position, SyzygyEncoding encoding, bool flip, int mirror, Span<int> squares, int filled)
    {
        var pieceCode = encoding.Pieces[filled] ^ (flip ? SyzygyMaterial.BlackPieceCode : 0);
        ulong pieces = position.GetPieceBitboard((PieceType)PieceTypeByCode[pieceCode]);
        do
        {
            squares[filled++] = BitOperations.TrailingZeroCount(pieces) ^ mirror;
            pieces &= pieces - 1;
        }
        while (pieces != 0);

        return filled;
    }
}

internal sealed class WdlTable : SyzygyTable
{
    private const uint Magic = 0x5d23e871;
    private const int HighestWdlValue = 4;

    private readonly SyzygyEncoding[] _encodings;
    private readonly PairsData[] _pairs;

    private WdlTable(MappedFile file, SyzygyMaterial material)
        : base(file, material, Magic)
    {
        var sides = material.IsSymmetric ? 1 : 2;
        _encodings = new SyzygyEncoding[FileCount * sides];

        var sizes = ReadEncodings(_encodings, sides, out var offset);
        var headers = ReadPairsHeaders(sizes, sides, isWdl: true, ref offset);
        _pairs = PlacePairs(headers, sides, offset);
    }

    public static WdlTable Open(string path, SyzygyMaterial material)
    {
        return Open(path, file => new WdlTable(file, material));
    }

    public bool TryProbe(Position position, ulong key, out int wdl)
    {
        Orient(position, key, out var flip, out var blackSide);
        Span<int> squares = stackalloc int[SyzygyEncoding.MaxPieces];
        var index = blackSide ? FileCount : 0;
        var filled = 0;
        if (Material.HasPawns)
        {
            filled = FillLeadingPawns(position, _encodings[0], flip, squares);
            index += SyzygyEncoding.MoveLeadingPawnToFront(squares, Material.LeadingPawns);
        }

        var encoding = _encodings[index];
        FillRemainingSquares(position, encoding, flip, squares, filled);
        if (!_pairs[index].TryDecompress(encoding.NormalizeAndEncode(squares, Material), out var value) || (byte)value > HighestWdlValue)
        {
            wdl = 0;
            return false;
        }

        wdl = (byte)value - 2;
        return true;
    }
}

internal enum DtzLookup
{
    Found,
    OtherSideToMove,
    Corrupt,
    Missing,
}

internal sealed unsafe class DtzTable : SyzygyTable
{
    private const uint Magic = 0xa50c66d7;
    private const int StoresBlackToMoveFlag = 1;
    private const int MappedFlag = 2;
    private const int WinPliesFlag = 4;
    private const int LossPliesFlag = 8;
    private const int WideMapFlag = 16;
    private const int MapsPerFile = 4;

    private readonly SyzygyEncoding[] _encodings;
    private readonly PairsData[] _pairs;
    private readonly byte[] _flags;
    private readonly DtzMap[] _maps;
    private readonly byte* _map;

    private DtzTable(MappedFile file, SyzygyMaterial material)
        : base(file, material, Magic)
    {
        _encodings = new SyzygyEncoding[FileCount];
        _maps = new DtzMap[FileCount * MapsPerFile];

        var sizes = ReadEncodings(_encodings, sides: 1, out var offset);
        var headers = ReadPairsHeaders(sizes, sides: 1, isWdl: false, ref offset);
        _flags = Array.ConvertAll(headers, header => header.Flags);

        var mapStart = offset;
        _map = file.Start + mapStart;
        for (var i = 0; i < FileCount; i++)
        {
            if ((_flags[i] & MappedFlag) == 0)
            {
                continue;
            }

            var isWide = (_flags[i] & WideMapFlag) != 0;
            if (isWide)
            {
                offset += offset & 1;
            }

            for (var map = 0; map < MapsPerFile; map++)
            {
                if (isWide)
                {
                    Require(offset + 2);
                    int length = BinaryPrimitives.ReadUInt16LittleEndian(Bytes(offset, 2));
                    _maps[i * MapsPerFile + map] = new DtzMap((int)(offset + 2 - mapStart), length);
                    offset += 2 + 2 * length;
                }
                else
                {
                    Require(offset + 1);
                    int length = file.Start[offset];
                    _maps[i * MapsPerFile + map] = new DtzMap((int)(offset + 1 - mapStart), length);
                    offset += 1 + length;
                }
            }
        }

        offset += offset & 1;
        _pairs = PlacePairs(headers, sides: 1, offset);
    }

    private readonly record struct DtzMap(int FirstEntryOffset, int Length);

    private static ReadOnlySpan<byte> WdlToMap => [1, 3, 0, 2, 0];

    private static ReadOnlySpan<byte> PliesFlagByWdl => [LossPliesFlag, 0, 0, 0, WinPliesFlag];

    public static DtzTable Open(string path, SyzygyMaterial material)
    {
        return Open(path, file => new DtzTable(file, material));
    }

    public DtzLookup Probe(Position position, ulong key, int wdl, out int dtz)
    {
        Orient(position, key, out var flip, out var blackSide);
        Span<int> squares = stackalloc int[SyzygyEncoding.MaxPieces];
        var index = 0;
        var filled = 0;
        if (Material.HasPawns)
        {
            filled = FillLeadingPawns(position, _encodings[0], flip, squares);
            index = SyzygyEncoding.MoveLeadingPawnToFront(squares, Material.LeadingPawns);
        }

        var flags = _flags[index];
        if (((flags & StoresBlackToMoveFlag) != 0) != blackSide && !Material.IsSymmetric)
        {
            dtz = 0;
            return DtzLookup.OtherSideToMove;
        }

        var encoding = _encodings[index];
        FillRemainingSquares(position, encoding, flip, squares, filled);
        if (!_pairs[index].TryDecompress(encoding.NormalizeAndEncode(squares, Material), out dtz))
        {
            return DtzLookup.Corrupt;
        }

        if ((flags & MappedFlag) != 0)
        {
            var map = _maps[index * MapsPerFile + WdlToMap[wdl + 2]];
            if (dtz >= map.Length)
            {
                dtz = 0;
                return DtzLookup.Corrupt;
            }

            var entries = _map + map.FirstEntryOffset;
            dtz = (flags & WideMapFlag) != 0
                ? BinaryPrimitives.ReadUInt16LittleEndian(new ReadOnlySpan<byte>(entries + 2 * dtz, 2))
                : entries[dtz];
        }

        if ((flags & PliesFlagByWdl[wdl + 2]) == 0 || (wdl & 1) != 0)
        {
            dtz *= 2;
        }

        return DtzLookup.Found;
    }
}
