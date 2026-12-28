```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method     | Scenario         | Mean     | Error     | StdDev    | Allocated |
|----------- |----------------- |---------:|----------:|----------:|----------:|
| **GetAttacks** | **Endgame**          | **3.676 ns** | **0.0058 ns** | **0.0052 ns** |         **-** |
| **GetAttacks** | **Kiwipete**         | **9.046 ns** | **0.0196 ns** | **0.0184 ns** |         **-** |
| **GetAttacks** | **StartingPosition** | **9.117 ns** | **0.0112 ns** | **0.0094 ns** |         **-** |
