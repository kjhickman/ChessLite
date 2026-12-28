```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario             | Mean      | Error     | StdDev    | Allocated |
|--------- |--------------------- |----------:|----------:|----------:|----------:|
| **ParseSan** | **Ambiguous**            | **27.295 ns** | **0.0574 ns** | **0.0509 ns** |         **-** |
| **ParseSan** | **Capture**              | **19.027 ns** | **0.0427 ns** | **0.0399 ns** |         **-** |
| **ParseSan** | **Castle**               | **17.566 ns** | **0.0149 ns** | **0.0124 ns** |         **-** |
| **ParseSan** | **Check**                | **19.691 ns** | **0.0256 ns** | **0.0227 ns** |         **-** |
| **ParseSan** | **DisambiguationByRank** | **18.403 ns** | **0.0432 ns** | **0.0383 ns** |         **-** |
| **ParseSan** | **Illegal**              | **25.915 ns** | **0.0523 ns** | **0.0489 ns** |         **-** |
| **ParseSan** | **KnightMove**           | **18.729 ns** | **0.0357 ns** | **0.0334 ns** |         **-** |
| **ParseSan** | **Malformed**            |  **5.387 ns** | **0.0034 ns** | **0.0027 ns** |         **-** |
| **ParseSan** | **PawnQuiet**            | **16.644 ns** | **0.0183 ns** | **0.0163 ns** |         **-** |
| **ParseSan** | **Promotion**            | **18.197 ns** | **0.0167 ns** | **0.0140 ns** |         **-** |
