```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method       | Scenario             | Mean     | Error     | StdDev    | Allocated |
|------------- |--------------------- |---------:|----------:|----------:|----------:|
| **IsSearchDraw** | **FiftyMoveClaimable**   | **4.385 ns** | **0.0408 ns** | **0.0361 ns** |         **-** |
| **IsSearchDraw** | **InsufficientMaterial** | **1.944 ns** | **0.0151 ns** | **0.0141 ns** |         **-** |
| **IsSearchDraw** | **Midgame**              | **1.721 ns** | **0.0169 ns** | **0.0158 ns** |         **-** |
| **IsSearchDraw** | **ThreefoldRepetition**  | **3.412 ns** | **0.0287 ns** | **0.0255 ns** |         **-** |
