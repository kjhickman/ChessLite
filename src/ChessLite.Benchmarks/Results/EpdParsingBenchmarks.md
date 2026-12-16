```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario        | Mean      | Error    | StdDev   | Gen0   | Allocated |
|--------- |---------------- |----------:|---------:|---------:|-------:|----------:|
| **ParseEpd** | **BestMoveAndId**   | **250.03 ns** | **4.962 ns** | **6.094 ns** | **0.0437** |     **832 B** |
| **ParseEpd** | **ClockOperations** | **235.01 ns** | **4.681 ns** | **5.572 ns** | **0.0435** |     **824 B** |
| **ParseEpd** | **Malformed**       |  **94.07 ns** | **1.108 ns** | **1.036 ns** |      **-** |         **-** |
| **ParseEpd** | **NoOperations**    | **147.26 ns** | **2.891 ns** | **4.238 ns** | **0.0264** |     **504 B** |
