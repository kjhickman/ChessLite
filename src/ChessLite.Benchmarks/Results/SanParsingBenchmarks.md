```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario             | Mean      | Error     | StdDev    | Allocated |
|--------- |--------------------- |----------:|----------:|----------:|----------:|
| **ParseSan** | **Ambiguous**            | **19.197 ns** | **0.3004 ns** | **0.2810 ns** |         **-** |
| **ParseSan** | **Capture**              | **13.285 ns** | **0.2013 ns** | **0.1784 ns** |         **-** |
| **ParseSan** | **Castle**               | **12.701 ns** | **0.1564 ns** | **0.1463 ns** |         **-** |
| **ParseSan** | **Check**                | **13.811 ns** | **0.1630 ns** | **0.1525 ns** |         **-** |
| **ParseSan** | **DisambiguationByRank** | **12.763 ns** | **0.1791 ns** | **0.1675 ns** |         **-** |
| **ParseSan** | **Illegal**              | **17.290 ns** | **0.1740 ns** | **0.1543 ns** |         **-** |
| **ParseSan** | **KnightMove**           | **12.903 ns** | **0.2116 ns** | **0.1979 ns** |         **-** |
| **ParseSan** | **Malformed**            |  **4.134 ns** | **0.0676 ns** | **0.0632 ns** |         **-** |
| **ParseSan** | **PawnQuiet**            | **11.306 ns** | **0.1878 ns** | **0.1757 ns** |         **-** |
| **ParseSan** | **Promotion**            | **11.768 ns** | **0.1876 ns** | **0.1663 ns** |         **-** |
