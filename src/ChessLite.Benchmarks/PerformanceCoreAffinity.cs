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

            var mask = CollectFastestCoreMask(start, length);
            return mask is > 0 and <= int.MaxValue ? (int)mask : null;
        }
    }

    private static nuint CollectFastestCoreMask(byte* start, int length)
    {
        var minEfficiency = byte.MaxValue;
        var maxEfficiency = byte.MinValue;
        nuint mask = 0;
        var offset = 0;
        while (offset + sizeof(ProcessorCoreRecordHeader) <= length)
        {
            var header = (ProcessorCoreRecordHeader*)(start + offset);
            if (header->Size <= 0 || offset + header->Size > length)
            {
                break;
            }

            minEfficiency = Math.Min(minEfficiency, header->EfficiencyClass);
            if (header->EfficiencyClass > maxEfficiency)
            {
                maxEfficiency = header->EfficiencyClass;
                mask = 0;
            }

            if (header->EfficiencyClass == maxEfficiency)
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

        return minEfficiency < maxEfficiency ? mask : 0;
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
