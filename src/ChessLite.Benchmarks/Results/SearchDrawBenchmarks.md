```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method       | Scenario             | Mean     | Error     | StdDev    | Allocated |
|------------- |--------------------- |---------:|----------:|----------:|----------:|
| **IsSearchDraw** | **FiftyMoveClaimable**   | **6.145 ns** | **0.0124 ns** | **0.0110 ns** |         **-** |
| **IsSearchDraw** | **InsufficientMaterial** | **2.704 ns** | **0.0031 ns** | **0.0026 ns** |         **-** |
| **IsSearchDraw** | **Midgame**              | **2.859 ns** | **0.0075 ns** | **0.0066 ns** |         **-** |
| **IsSearchDraw** | **ThreefoldRepetition**  | **4.368 ns** | **0.0100 ns** | **0.0089 ns** |         **-** |
