```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method               | Mean         | Error     | StdDev    | Allocated |
|--------------------- |-------------:|----------:|----------:|----------:|
| TryProbeWdl          |   188.721 ns | 0.2403 ns | 0.2130 ns |         - |
| TryProbeDtz          | 3,092.716 ns | 9.8988 ns | 8.7751 ns |         - |
| TryProbeWdlUncovered |     1.366 ns | 0.0023 ns | 0.0022 ns |         - |
