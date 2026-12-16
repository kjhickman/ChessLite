```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method            | Scenario             | Mean      | Error     | StdDev    | Allocated |
|------------------ |--------------------- |----------:|----------:|----------:|----------:|
| **GetPositionStatus** | **Checkmate**            | **20.306 ns** | **0.3554 ns** | **0.2968 ns** |         **-** |
| **GetPositionStatus** | **InsufficientMaterial** |  **9.091 ns** | **0.3315 ns** | **0.4961 ns** |         **-** |
| **GetPositionStatus** | **Midgame**              |  **8.485 ns** | **0.4264 ns** | **0.6382 ns** |         **-** |
| **GetPositionStatus** | **Stalemate**            | **10.133 ns** | **0.5442 ns** | **0.8146 ns** |         **-** |
| **GetPositionStatus** | **StartingPosition**     |  **8.531 ns** | **0.2708 ns** | **0.3970 ns** |         **-** |
