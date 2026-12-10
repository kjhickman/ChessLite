using System.Buffers.Binary;

namespace ChessLite.Syzygy;

internal sealed unsafe class PairsData
{
    private const int NoRightSymbol = 0x0fff;

    private readonly bool _isConstant;
    private readonly int _constantValue;
    private readonly int _blockSizeBits;
    private readonly long _blockSize;
    private readonly long _realBlockCount;
    private readonly long _sizeEntryCount;
    private readonly int _indexBits;
    private readonly int _minLength;
    private readonly byte* _lengthOffsets;
    private readonly byte* _symbolPatterns;
    private readonly byte[] _symbolLengths = [];
    private readonly ulong[] _lengthBases = [];
    private readonly byte* _indexTable;
    private readonly byte* _sizeTable;
    private readonly byte* _data;

    public PairsData(PairsHeader header, byte* indexTable, byte* sizeTable, byte* data)
    {
        _isConstant = header.IsConstant;
        _constantValue = header.ConstantValue;
        if (_isConstant)
        {
            return;
        }

        _blockSizeBits = header.BlockSizeBits;
        _blockSize = 1L << _blockSizeBits;
        _realBlockCount = header.RealBlockCount;
        _sizeEntryCount = header.SizeEntryCount;
        _indexBits = header.IndexBits;
        _minLength = header.MinLength;
        _lengthOffsets = header.LengthOffsets;
        _symbolPatterns = header.SymbolPatterns;
        _indexTable = indexTable;
        _sizeTable = sizeTable;
        _data = data;

        _symbolLengths = new byte[header.SymbolCount];
        MeasureSymbols();

        _lengthBases = new ulong[header.LengthCount];
        for (var i = _lengthBases.Length - 2; i >= 0; i--)
        {
            _lengthBases[i] = (_lengthBases[i + 1] + ReadUInt16(_lengthOffsets + 2 * i) - ReadUInt16(_lengthOffsets + 2 * (i + 1))) / 2;
        }

        for (var i = 0; i < _lengthBases.Length; i++)
        {
            _lengthBases[i] <<= 64 - (_minLength + i);
        }

        RequireDecodableSymbols();
    }

    private enum SymbolState : byte
    {
        Unvisited,
        Visiting,
        Measured,
    }

    public bool TryDecompress(long index, out int value)
    {
        if (_isConstant)
        {
            value = _constantValue;
            return true;
        }

        value = 0;
        if (!TryLocateBlock(index, out var block, out var literalIndex))
        {
            return false;
        }

        var stream = _data + (block << _blockSizeBits);
        var blockEnd = stream + _blockSize;
        var code = BinaryPrimitives.ReadUInt64BigEndian(new ReadOnlySpan<byte>(stream, 8));
        stream += 8;
        var consumedBits = 0;
        int symbol;

        while (true)
        {
            var length = _minLength;
            while (code < _lengthBases[length - _minLength])
            {
                length++;
            }

            symbol = ReadUInt16(_lengthOffsets + 2 * (length - _minLength))
                + (int)((code - _lengthBases[length - _minLength]) >> (64 - length));
            if (literalIndex < _symbolLengths[symbol] + 1)
            {
                break;
            }

            literalIndex -= _symbolLengths[symbol] + 1;
            code <<= length;
            consumedBits += length;
            if (consumedBits >= 32)
            {
                if (stream > blockEnd)
                {
                    return false;
                }

                consumedBits -= 32;
                code |= (ulong)BinaryPrimitives.ReadUInt32BigEndian(new ReadOnlySpan<byte>(stream, 4)) << consumedBits;
                stream += 4;
            }
        }

        while (_symbolLengths[symbol] != 0)
        {
            var pattern = _symbolPatterns + 3 * symbol;
            var left = ((pattern[1] & 0x0f) << 8) | pattern[0];
            if (literalIndex < _symbolLengths[left] + 1)
            {
                symbol = left;
            }
            else
            {
                literalIndex -= _symbolLengths[left] + 1;
                symbol = (pattern[2] << 4) | (pattern[1] >> 4);
            }
        }

        var leaf = _symbolPatterns + 3 * symbol;
        value = leaf[0] | ((leaf[1] & 0x0f) << 8);
        return true;
    }

    private bool TryLocateBlock(long index, out long block, out int literalIndex)
    {
        var indexEntry = _indexTable + 6 * (index >> _indexBits);
        block = ReadUInt32(indexEntry);
        literalIndex = (int)(index & ((1L << _indexBits) - 1)) - (1 << (_indexBits - 1)) + ReadUInt16(indexEntry + 4);
        if (block >= _sizeEntryCount)
        {
            return false;
        }

        if (literalIndex < 0)
        {
            while (literalIndex < 0)
            {
                if (--block < 0)
                {
                    return false;
                }

                literalIndex += BlockLength(block) + 1;
            }
        }
        else
        {
            while (literalIndex > BlockLength(block))
            {
                literalIndex -= BlockLength(block) + 1;
                if (++block >= _sizeEntryCount)
                {
                    return false;
                }
            }
        }

        return block < _realBlockCount;
    }

    private void RequireDecodableSymbols()
    {
        var symbolCount = (ulong)_symbolLengths.Length;
        var highestCode = ulong.MaxValue;
        for (var i = 0; i < _lengthBases.Length; i++)
        {
            var lengthBase = _lengthBases[i];
            if (highestCode >= lengthBase
                && ReadUInt16(_lengthOffsets + 2 * i) + ((highestCode - lengthBase) >> (64 - (_minLength + i))) >= symbolCount)
            {
                throw new InvalidDataException("Corrupted tablebase code lengths.");
            }

            if (lengthBase == 0)
            {
                return;
            }

            highestCode = Math.Min(highestCode, lengthBase - 1);
        }
    }

    private void MeasureSymbols()
    {
        Span<SymbolState> states = stackalloc SymbolState[_symbolLengths.Length];
        states.Clear();
        Span<ushort> pending = stackalloc ushort[_symbolLengths.Length];
        for (var root = 0; root < states.Length; root++)
        {
            var pendingCount = 0;
            if (states[root] == SymbolState.Unvisited)
            {
                pending[pendingCount++] = (ushort)root;
            }

            while (pendingCount > 0)
            {
                var symbol = pending[pendingCount - 1];
                var pattern = _symbolPatterns + 3 * symbol;
                var right = (pattern[2] << 4) | (pattern[1] >> 4);
                if (right == NoRightSymbol)
                {
                    states[symbol] = SymbolState.Measured;
                    pendingCount--;
                    continue;
                }

                states[symbol] = SymbolState.Visiting;
                var left = ((pattern[1] & 0x0f) << 8) | pattern[0];
                if (left >= states.Length
                    || right >= states.Length
                    || states[left] == SymbolState.Visiting
                    || states[right] == SymbolState.Visiting)
                {
                    throw new InvalidDataException("Corrupted tablebase symbol table.");
                }

                if (states[left] == SymbolState.Unvisited)
                {
                    pending[pendingCount++] = (ushort)left;
                }
                else if (states[right] == SymbolState.Unvisited)
                {
                    pending[pendingCount++] = (ushort)right;
                }
                else
                {
                    _symbolLengths[symbol] = unchecked((byte)(_symbolLengths[left] + _symbolLengths[right] + 1));
                    states[symbol] = SymbolState.Measured;
                    pendingCount--;
                }
            }
        }
    }

    private int BlockLength(long block) => ReadUInt16(_sizeTable + 2 * block);

    private static ushort ReadUInt16(byte* source) => BinaryPrimitives.ReadUInt16LittleEndian(new ReadOnlySpan<byte>(source, 2));

    private static uint ReadUInt32(byte* source) => BinaryPrimitives.ReadUInt32LittleEndian(new ReadOnlySpan<byte>(source, 4));
}
