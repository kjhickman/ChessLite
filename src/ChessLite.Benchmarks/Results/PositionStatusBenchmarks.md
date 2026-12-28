```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method            | Scenario             | Mean      | Error     | StdDev    | Allocated |
|------------------ |--------------------- |----------:|----------:|----------:|----------:|
| **GetPositionStatus** | **Checkmate**            | **28.112 ns** | **0.0295 ns** | **0.0246 ns** |         **-** |
| **GetPositionStatus** | **InsufficientMaterial** | **10.307 ns** | **0.0150 ns** | **0.0140 ns** |         **-** |
| **GetPositionStatus** | **Midgame**              |  **9.387 ns** | **0.0121 ns** | **0.0108 ns** |         **-** |
| **GetPositionStatus** | **Stalemate**            | **12.966 ns** | **0.0227 ns** | **0.0212 ns** |         **-** |
| **GetPositionStatus** | **StartingPosition**     |  **9.387 ns** | **0.0088 ns** | **0.0073 ns** |         **-** |
