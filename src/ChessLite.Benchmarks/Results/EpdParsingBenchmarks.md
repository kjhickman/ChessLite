```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario        | Mean     | Error   | StdDev   | Gen0   | Allocated |
|--------- |---------------- |---------:|--------:|---------:|-------:|----------:|
| **ParseEpd** | **BestMoveAndId**   | **335.3 ns** | **3.58 ns** |  **3.34 ns** | **0.0439** |     **832 B** |
| **ParseEpd** | **ClockOperations** | **314.4 ns** | **7.18 ns** | **10.74 ns** | **0.0428** |     **824 B** |
| **ParseEpd** | **Malformed**       | **110.5 ns** | **1.31 ns** |  **1.22 ns** |      **-** |         **-** |
| **ParseEpd** | **NoOperations**    | **187.7 ns** | **2.90 ns** |  **2.71 ns** | **0.0265** |     **504 B** |
