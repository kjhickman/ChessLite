using System.Runtime.CompilerServices;

namespace ChessLite.Tests;

internal static class Allocations
{
    private const int WarmupRuns = 40;
    private const int MeasuredRuns = 5;

    internal const int RunCount = WarmupRuns + MeasuredRuns;

    internal static long FewestBytesPerRun(int callsPerRun, Action action)
    {
        for (var run = 0; run < WarmupRuns; run++)
        {
            _ = BytesAllocatedBy(callsPerRun, action);
        }

        var fewest = long.MaxValue;
        for (var run = 0; run < MeasuredRuns; run++)
        {
            fewest = Math.Min(fewest, BytesAllocatedBy(callsPerRun, action));
        }

        return fewest;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long BytesAllocatedBy(int calls, Action action)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var call = 0; call < calls; call++)
        {
            action();
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
