using System.Reflection;
using System.Runtime.Versioning;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.ConsoleArguments;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains;
using BenchmarkDotNet.Toolchains.CsProj;
using BenchmarkDotNet.Toolchains.DotNetCli;
using ChessLite.Benchmarks;

var (_, parsed, _) = ConfigParser.Parse(args, NullLogger.Instance);
var config = parsed?.GetJobs().Any(job => job.Infrastructure.Toolchain is not null) == true
    ? DefaultConfig.Instance
    : DefaultConfig.Instance.AddJob(new Job().WithToolchain(ThisProjectToolchain.Create()).AsMutator());

BenchmarkSwitcher.FromAssembly(typeof(PerftBenchmarks).Assembly).Run(args, config);

internal static class ThisProjectToolchain
{
    internal static IToolchain Create()
    {
        var framework = new FrameworkName(AppContext.TargetFrameworkName!).Version;
        var moniker = $"net{framework.Major}.{framework.Minor}";
        return new Toolchain(
            moniker,
            new ThisProjectGenerator(moniker),
            new DotNetCliBuilder(moniker),
            new DotNetCliExecutor(customDotNetCliPath: null!));
    }

    private sealed class ThisProjectGenerator(string moniker)
        : CsProjGenerator(moniker, cliPath: null!, packagesPath: null!, runtimeFrameworkVersion: null!)
    {
        protected override FileInfo GetProjectFilePath(Type benchmarkTarget, ILogger logger) => new(
            benchmarkTarget.Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ProjectPath").Value!);
    }
}
