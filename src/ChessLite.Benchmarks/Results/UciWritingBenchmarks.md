```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario       | Mean     | Error     | StdDev    | Gen0   | Allocated |
|--------- |--------------- |---------:|----------:|----------:|-------:|----------:|
| **WriteUci** | **Chess960Castle** | **6.150 ns** | **0.0959 ns** | **0.0850 ns** | **0.0017** |      **32 B** |
| **WriteUci** | **Promotion**      | **5.786 ns** | **0.0776 ns** | **0.0606 ns** | **0.0017** |      **32 B** |
| **WriteUci** | **QuietMove**      | **5.564 ns** | **0.0743 ns** | **0.0659 ns** | **0.0017** |      **32 B** |
