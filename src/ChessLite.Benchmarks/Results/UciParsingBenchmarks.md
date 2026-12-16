```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario          | Mean      | Error     | StdDev    | Allocated |
|--------- |------------------ |----------:|----------:|----------:|----------:|
| **ParseUci** | **Capture**           |  **6.536 ns** | **0.0557 ns** | **0.0494 ns** |         **-** |
| **ParseUci** | **Chess960Castle**    | **13.062 ns** | **0.1285 ns** | **0.1073 ns** |         **-** |
| **ParseUci** | **EnPassant**         |  **7.823 ns** | **0.1070 ns** | **0.0893 ns** |         **-** |
| **ParseUci** | **IllegalWellFormed** |  **4.647 ns** | **0.0595 ns** | **0.0528 ns** |         **-** |
| **ParseUci** | **Malformed**         |  **2.043 ns** | **0.0320 ns** | **0.0299 ns** |         **-** |
| **ParseUci** | **Promotion**         |  **8.358 ns** | **0.0879 ns** | **0.0822 ns** |         **-** |
| **ParseUci** | **QuietMove**         |  **7.491 ns** | **0.0824 ns** | **0.0771 ns** |         **-** |
| **ParseUci** | **ShortCastle**       | **12.838 ns** | **0.1655 ns** | **0.1467 ns** |         **-** |
