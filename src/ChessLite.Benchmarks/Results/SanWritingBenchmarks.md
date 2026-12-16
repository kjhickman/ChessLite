```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario       | Mean      | Error     | StdDev    | Gen0   | Allocated |
|--------- |--------------- |----------:|----------:|----------:|-------:|----------:|
| **WriteSan** | **Capture**        | **15.963 ns** | **0.2211 ns** | **0.1846 ns** | **0.0017** |      **32 B** |
| **WriteSan** | **Castle**         |  **9.876 ns** | **0.1941 ns** | **0.2311 ns** | **0.0017** |      **32 B** |
| **WriteSan** | **Check**          | **34.457 ns** | **0.1618 ns** | **0.1513 ns** | **0.0017** |      **32 B** |
| **WriteSan** | **Checkmate**      | **43.231 ns** | **0.2285 ns** | **0.2026 ns** | **0.0016** |      **32 B** |
| **WriteSan** | **Disambiguation** | **20.067 ns** | **0.3801 ns** | **0.3903 ns** | **0.0017** |      **32 B** |
| **WriteSan** | **PawnQuiet**      | **10.367 ns** | **0.2066 ns** | **0.2896 ns** | **0.0017** |      **32 B** |
| **WriteSan** | **Promotion**      | **10.953 ns** | **0.2188 ns** | **0.2844 ns** | **0.0017** |      **32 B** |
