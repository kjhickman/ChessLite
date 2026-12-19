```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method            | Scenario             | Mean      | Error     | StdDev    | Allocated |
|------------------ |--------------------- |----------:|----------:|----------:|----------:|
| **GetPositionStatus** | **Checkmate**            | **28.116 ns** | **0.0712 ns** | **0.0556 ns** |         **-** |
| **GetPositionStatus** | **InsufficientMaterial** | **10.292 ns** | **0.0150 ns** | **0.0126 ns** |         **-** |
| **GetPositionStatus** | **Midgame**              |  **9.347 ns** | **0.0062 ns** | **0.0048 ns** |         **-** |
| **GetPositionStatus** | **Stalemate**            | **12.926 ns** | **0.0230 ns** | **0.0215 ns** |         **-** |
| **GetPositionStatus** | **StartingPosition**     |  **9.353 ns** | **0.0153 ns** | **0.0135 ns** |         **-** |
