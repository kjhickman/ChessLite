using System.Globalization;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Running;
using ChessLite.Benchmarks;

var effectiveArgs = ApplyDefaultAffinity(args);
var config = DefaultConfig.Instance.AddDiagnoser(MemoryDiagnoser.Default);
var summaries = BenchmarkSwitcher.FromAssembly(typeof(PerftBenchmarks).Assembly).Run(effectiveArgs, config);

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
    string[] options = ["--affinity", "--help", "-?", "--version", "--info", "--list"];
    return args.Any(arg => options.Contains(arg, StringComparer.OrdinalIgnoreCase)
        || arg.StartsWith("--affinity=", StringComparison.OrdinalIgnoreCase));
}
