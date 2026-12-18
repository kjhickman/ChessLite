```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method            | Scenario             | Mean      | Error     | StdDev    | Allocated |
|------------------ |--------------------- |----------:|----------:|----------:|----------:|
| **GetPositionStatus** | **Checkmate**            | **21.007 ns** | **0.3684 ns** | **0.3446 ns** |         **-** |
| **GetPositionStatus** | **InsufficientMaterial** |  **7.195 ns** | **0.0516 ns** | **0.0483 ns** |         **-** |
| **GetPositionStatus** | **Midgame**              |  **8.004 ns** | **0.1139 ns** | **0.1065 ns** |         **-** |
| **GetPositionStatus** | **Stalemate**            |  **9.774 ns** | **0.1325 ns** | **0.1174 ns** |         **-** |
| **GetPositionStatus** | **StartingPosition**     |  **7.683 ns** | **0.1015 ns** | **0.0847 ns** |         **-** |
