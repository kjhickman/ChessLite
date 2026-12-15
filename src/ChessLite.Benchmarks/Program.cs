using BenchmarkDotNet.Running;
using ChessLite.Benchmarks;

var summaries = BenchmarkSwitcher.FromAssembly(typeof(PerftBenchmarks).Assembly).Run(args);

var failed = summaries.Any(summary => summary.HasCriticalValidationErrors || summary.Reports.Any(report => !report.Success));

return failed ? 1 : 0;
