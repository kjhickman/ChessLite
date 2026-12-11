using System.Runtime.CompilerServices;

namespace ChessLite.Tests;

internal static class Allocations
{
    private const int WarmupRuns = 40;
    private const int MeasuredRuns = 5;

    internal static long FewestBytesPerRun(Action action)
    {
        for (var run = 0; run < WarmupRuns; run++)
        {
            action();
        }

        var fewest = long.MaxValue;
        for (var run = 0; run < MeasuredRuns; run++)
        {
            fewest = Math.Min(fewest, BytesAllocatedBy(action));
        }

        return fewest;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long BytesAllocatedBy(Action action)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        action();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
