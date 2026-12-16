```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method             | Scenario | Mean      | Error     | StdDev    | Allocated |
|------------------- |--------- |----------:|----------:|----------:|----------:|
| **IsSearchRepetition** | **Hit**      |  **1.331 ns** | **0.0492 ns** | **0.0736 ns** |         **-** |
| **IsSearchRepetition** | **Miss100**  | **19.615 ns** | **0.6628 ns** | **0.9920 ns** |         **-** |
| **IsSearchRepetition** | **Miss20**   |  **4.315 ns** | **0.0310 ns** | **0.0275 ns** |         **-** |
