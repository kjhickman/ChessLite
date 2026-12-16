using System.Runtime.InteropServices;

namespace ChessLite.Benchmarks;

internal static unsafe class PerformanceCoreAffinity
{
    private const int RelationProcessorCore = 0;

    public static int? TryGetMask()
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        var length = 0;
        GetLogicalProcessorInformationEx(RelationProcessorCore, null, ref length);
        if (length <= 0)
        {
            return null;
        }

        var buffer = new byte[length];
        fixed (byte* start = buffer)
        {
            if (!GetLogicalProcessorInformationEx(RelationProcessorCore, start, ref length))
            {
                return null;
            }

            if (!TryGetEfficiencyRange(start, length, out var minEfficiency, out var maxEfficiency)
                || minEfficiency >= maxEfficiency)
            {
                return null;
            }

            var mask = CollectGroupZeroMask(start, length, maxEfficiency);
            if (mask == 0 || mask > int.MaxValue)
            {
                return null;
            }

            return (int)mask;
        }
    }

    private static bool TryGetEfficiencyRange(byte* start, int length, out byte minEfficiency, out byte maxEfficiency)
    {
        minEfficiency = byte.MaxValue;
        maxEfficiency = byte.MinValue;
        var found = false;

        var offset = 0;
        while (offset + sizeof(ProcessorCoreRecordHeader) <= length)
        {
            var header = (ProcessorCoreRecordHeader*)(start + offset);
            if (header->Size <= 0 || offset + header->Size > length)
            {
                break;
            }

            if (header->Relationship == RelationProcessorCore)
            {
                found = true;
                minEfficiency = Math.Min(minEfficiency, header->EfficiencyClass);
                maxEfficiency = Math.Max(maxEfficiency, header->EfficiencyClass);
            }

            offset += header->Size;
        }

        return found;
    }

    private static nuint CollectGroupZeroMask(byte* start, int length, byte targetEfficiency)
    {
        nuint mask = 0;
        var offset = 0;
        while (offset + sizeof(ProcessorCoreRecordHeader) <= length)
        {
            var header = (ProcessorCoreRecordHeader*)(start + offset);
            if (header->Size <= 0 || offset + header->Size > length)
            {
                break;
            }

            if (header->Relationship == RelationProcessorCore && header->EfficiencyClass == targetEfficiency)
            {
                var groups = (GroupAffinity*)(start + offset + sizeof(ProcessorCoreRecordHeader));
                for (var i = 0; i < header->GroupCount; i++)
                {
                    if (groups[i].Group == 0)
                    {
                        mask |= groups[i].Mask;
                    }
                }
            }

            offset += header->Size;
        }

        return mask;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetLogicalProcessorInformationEx(
        int relationshipType,
        byte* buffer,
        ref int returnLength);

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessorCoreRecordHeader
    {
        public int Relationship;
        public int Size;
        public byte Flags;
        public byte EfficiencyClass;
        private fixed byte _reserved[20];
        public ushort GroupCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GroupAffinity
    {
        public nuint Mask;
        public ushort Group;
        private fixed ushort _reserved[3];
    }
}
