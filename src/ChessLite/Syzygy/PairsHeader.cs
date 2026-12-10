using System.Buffers.Binary;

namespace ChessLite.Syzygy;

internal sealed unsafe class PairsHeader
{
    private const int ConstantFlag = 0x80;
    private const int ConstantSize = 2;
    private const int FixedSize = 12;
    private const int MaxSymbols = 4096;
    private const int MaxCodeLength = 32;
    private const int MaxBlockSizeBits = 31;
    private const int MaxIndexBits = 31;

    private PairsHeader(byte* start, bool isWdl)
    {
        Flags = start[0];
        IsConstant = true;
        ConstantValue = isWdl ? start[1] : 0;
        Size = ConstantSize;
    }

    private PairsHeader(MappedFile file, long offset, long tableSize)
    {
        var start = file.Start + offset;
        Flags = start[0];
        BlockSizeBits = start[1];
        IndexBits = start[2];
        RealBlockCount = BinaryPrimitives.ReadUInt32LittleEndian(new ReadOnlySpan<byte>(start + 4, 4));
        SizeEntryCount = RealBlockCount + start[3];
        int maxLength = start[8];
        MinLength = start[9];
        LengthCount = maxLength - MinLength + 1;
        if (BlockSizeBits > MaxBlockSizeBits
            || IndexBits is 0 or > MaxIndexBits
            || RealBlockCount == 0
            || MinLength == 0
            || LengthCount <= 0
            || maxLength > MaxCodeLength)
        {
            throw new InvalidDataException("Corrupted tablebase compression header.");
        }

        RequireAvailable(file, offset, FixedSize + 2 * LengthCount);
        LengthOffsets = start + 10;
        SymbolCount = BinaryPrimitives.ReadUInt16LittleEndian(new ReadOnlySpan<byte>(start + 10 + 2 * LengthCount, 2));
        if (SymbolCount is 0 or >= MaxSymbols)
        {
            throw new InvalidDataException("Corrupted tablebase symbol table.");
        }

        Size = FixedSize + 2 * LengthCount + 3 * SymbolCount + (SymbolCount & 1);
        RequireAvailable(file, offset, Size);
        SymbolPatterns = start + FixedSize + 2 * LengthCount;

        var indexCount = checked(tableSize + (1L << IndexBits) - 1) >> IndexBits;
        IndexTableSize = checked(6 * indexCount);
        SizeTableSize = 2 * SizeEntryCount;
        DataSize = RealBlockCount << BlockSizeBits;
    }

    public byte Flags { get; }

    public bool IsConstant { get; }

    public int ConstantValue { get; }

    public int Size { get; }

    public int BlockSizeBits { get; }

    public int IndexBits { get; }

    public long RealBlockCount { get; }

    public long SizeEntryCount { get; }

    public int MinLength { get; }

    public int LengthCount { get; }

    public int SymbolCount { get; }

    public byte* LengthOffsets { get; }

    public byte* SymbolPatterns { get; }

    public long IndexTableSize { get; }

    public long SizeTableSize { get; }

    public long DataSize { get; }

    public static PairsHeader Read(MappedFile file, ref long offset, long tableSize, bool isWdl)
    {
        RequireAvailable(file, offset, FixedSize);
        var header = (file.Start[offset] & ConstantFlag) != 0
            ? new PairsHeader(file.Start + offset, isWdl)
            : new PairsHeader(file, offset, tableSize);
        offset += header.Size;
        return header;
    }

    private static void RequireAvailable(MappedFile file, long offset, long size)
    {
        if (size > file.Length - offset)
        {
            throw new InvalidDataException("Truncated tablebase file.");
        }
    }
}
