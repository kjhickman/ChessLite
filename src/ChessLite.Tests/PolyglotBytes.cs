using System.Buffers.Binary;

namespace ChessLite.Tests;

internal readonly record struct RawBookEntry(ulong Key, string Move, ushort Weight);

internal static class PolyglotBytes
{
    internal const int EntrySize = 16;

    internal static ushort Encode(string uci)
    {
        var from = Enum.Parse<Square>(uci[..2]);
        var to = Enum.Parse<Square>(uci[2..4]);
        var promotion = uci.Length == 5 ? "nbrq".IndexOf(uci[4]) + 1 : 0;
        return (ushort)(promotion << 12 | (int)from << 6 | (int)to);
    }

    internal static byte[] Book(params RawBookEntry[] entries)
    {
        var bytes = new byte[EntrySize * entries.Length];
        for (var index = 0; index < entries.Length; index++)
        {
            var entry = bytes.AsSpan(EntrySize * index, EntrySize);
            BinaryPrimitives.WriteUInt64BigEndian(entry, entries[index].Key);
            BinaryPrimitives.WriteUInt16BigEndian(entry[8..], Encode(entries[index].Move));
            BinaryPrimitives.WriteUInt16BigEndian(entry[10..], entries[index].Weight);
        }

        return bytes;
    }
}
