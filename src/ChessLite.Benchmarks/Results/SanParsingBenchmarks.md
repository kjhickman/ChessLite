```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario             | Mean      | Error     | StdDev    | Allocated |
|--------- |--------------------- |----------:|----------:|----------:|----------:|
| **ParseSan** | **Ambiguous**            | **27.553 ns** | **0.1534 ns** | **0.1435 ns** |         **-** |
| **ParseSan** | **Capture**              | **19.218 ns** | **0.3507 ns** | **0.3280 ns** |         **-** |
| **ParseSan** | **Castle**               | **17.748 ns** | **0.2172 ns** | **0.1926 ns** |         **-** |
| **ParseSan** | **Check**                | **20.159 ns** | **0.1434 ns** | **0.1271 ns** |         **-** |
| **ParseSan** | **DisambiguationByRank** | **18.457 ns** | **0.0290 ns** | **0.0227 ns** |         **-** |
| **ParseSan** | **Illegal**              | **26.044 ns** | **0.0790 ns** | **0.0700 ns** |         **-** |
| **ParseSan** | **KnightMove**           | **18.834 ns** | **0.0956 ns** | **0.0848 ns** |         **-** |
| **ParseSan** | **Malformed**            |  **5.452 ns** | **0.0545 ns** | **0.0510 ns** |         **-** |
| **ParseSan** | **PawnQuiet**            | **16.804 ns** | **0.0778 ns** | **0.0607 ns** |         **-** |
| **ParseSan** | **Promotion**            | **18.672 ns** | **0.0519 ns** | **0.0486 ns** |         **-** |
