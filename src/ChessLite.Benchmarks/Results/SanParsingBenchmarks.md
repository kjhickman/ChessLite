```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario             | Mean      | Error     | StdDev    | Allocated |
|--------- |--------------------- |----------:|----------:|----------:|----------:|
| **ParseSan** | **Ambiguous**            | **17.721 ns** | **0.1545 ns** | **0.1370 ns** |         **-** |
| **ParseSan** | **Capture**              | **12.013 ns** | **0.0596 ns** | **0.0528 ns** |         **-** |
| **ParseSan** | **Castle**               | **12.111 ns** | **0.0954 ns** | **0.0892 ns** |         **-** |
| **ParseSan** | **Check**                | **12.685 ns** | **0.1340 ns** | **0.1253 ns** |         **-** |
| **ParseSan** | **DisambiguationByRank** | **11.943 ns** | **0.1060 ns** | **0.0940 ns** |         **-** |
| **ParseSan** | **Illegal**              | **17.171 ns** | **0.2292 ns** | **0.1914 ns** |         **-** |
| **ParseSan** | **KnightMove**           | **14.814 ns** | **0.4275 ns** | **0.6398 ns** |         **-** |
| **ParseSan** | **Malformed**            |  **4.829 ns** | **0.1360 ns** | **0.2036 ns** |         **-** |
| **ParseSan** | **PawnQuiet**            | **10.892 ns** | **0.1802 ns** | **0.1504 ns** |         **-** |
| **ParseSan** | **Promotion**            | **10.782 ns** | **0.1368 ns** | **0.1280 ns** |         **-** |
