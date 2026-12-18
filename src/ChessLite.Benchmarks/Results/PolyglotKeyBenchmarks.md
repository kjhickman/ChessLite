```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method | Scenario           | Mean     | Error    | StdDev   | Allocated |
|------- |------------------- |---------:|---------:|---------:|----------:|
| **Key**    | **CastlingMiddlegame** | **17.38 ns** | **0.128 ns** | **0.114 ns** |         **-** |
| **Key**    | **EnPassant**          | **16.98 ns** | **0.329 ns** | **0.365 ns** |         **-** |
| **Key**    | **Endgame**            | **13.62 ns** | **0.272 ns** | **0.254 ns** |         **-** |
| **Key**    | **StartingPosition**   | **21.83 ns** | **0.276 ns** | **0.259 ns** |         **-** |
