using System.Globalization;
using BenchmarkDotNet.Running;
using ChessLite.Benchmarks;

var effectiveArgs = ApplyDefaultAffinity(args);
var summaries = BenchmarkSwitcher.FromAssembly(typeof(PerftBenchmarks).Assembly).Run(effectiveArgs);

var failed = summaries.Any(summary => summary.HasCriticalValidationErrors || summary.Reports.Any(report => !report.Success));

return failed ? 1 : 0;

static string[] ApplyDefaultAffinity(string[] args)
{
    if (HasAffinityOrInfoOption(args) || PerformanceCoreAffinity.TryGetMask() is not { } mask)
    {
        return args;
    }

    return [.. args, "--affinity", mask.ToString(CultureInfo.InvariantCulture)];
}

static bool HasAffinityOrInfoOption(string[] args)
{
    foreach (var arg in args)
    {
        if (arg.Equals("--affinity", StringComparison.OrdinalIgnoreCase)
            || arg.StartsWith("--affinity=", StringComparison.OrdinalIgnoreCase)
            || arg.Equals("--help", StringComparison.OrdinalIgnoreCase)
            || arg.Equals("-?", StringComparison.Ordinal)
            || arg.Equals("--version", StringComparison.OrdinalIgnoreCase)
            || arg.Equals("--info", StringComparison.OrdinalIgnoreCase)
            || arg.Equals("--list", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
    }

    return false;
}
