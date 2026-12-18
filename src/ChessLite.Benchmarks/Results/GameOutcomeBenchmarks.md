```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method     | OutcomeScenario      | Mean      | Error     | StdDev    | Allocated |
|----------- |--------------------- |----------:|----------:|----------:|----------:|
| **GetOutcome** | **Checkmate**            | **24.171 ns** | **0.2410 ns** | **0.2254 ns** |         **-** |
| **GetOutcome** | **FivefoldRepetition**   | **10.723 ns** | **0.1068 ns** | **0.0999 ns** |         **-** |
| **GetOutcome** | **InsufficientMaterial** |  **4.896 ns** | **0.0452 ns** | **0.0423 ns** |         **-** |
| **GetOutcome** | **Midgame**              |  **8.351 ns** | **0.0792 ns** | **0.0741 ns** |         **-** |
| **GetOutcome** | **SeventyFiveMoveRule**  |  **8.869 ns** | **0.1102 ns** | **0.1030 ns** |         **-** |
| **GetOutcome** | **Stalemate**            | **11.007 ns** | **0.2016 ns** | **0.1886 ns** |         **-** |
| **GetOutcome** | **StartingPosition**     |  **8.265 ns** | **0.1340 ns** | **0.1254 ns** |         **-** |
