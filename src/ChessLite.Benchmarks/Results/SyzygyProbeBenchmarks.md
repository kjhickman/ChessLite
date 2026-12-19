```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method               | Mean         | Error      | StdDev     | Allocated |
|--------------------- |-------------:|-----------:|-----------:|----------:|
| TryProbeWdl          |   188.185 ns |  0.4009 ns |  0.3554 ns |         - |
| TryProbeDtz          | 3,095.050 ns | 12.4449 ns | 11.6410 ns |         - |
| TryProbeWdlUncovered |     1.371 ns |  0.0064 ns |  0.0057 ns |         - |
