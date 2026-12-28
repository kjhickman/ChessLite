```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario       | Mean     | Error    | StdDev   | Gen0   | Allocated |
|--------- |--------------- |---------:|---------:|---------:|-------:|----------:|
| **WriteSan** | **Capture**        | **24.40 ns** | **0.061 ns** | **0.057 ns** | **0.0051** |      **32 B** |
| **WriteSan** | **Castle**         | **13.83 ns** | **0.035 ns** | **0.033 ns** | **0.0051** |      **32 B** |
| **WriteSan** | **Check**          | **50.05 ns** | **0.129 ns** | **0.121 ns** | **0.0050** |      **32 B** |
| **WriteSan** | **Checkmate**      | **69.10 ns** | **0.121 ns** | **0.107 ns** | **0.0050** |      **32 B** |
| **WriteSan** | **Disambiguation** | **27.75 ns** | **0.054 ns** | **0.051 ns** | **0.0050** |      **32 B** |
| **WriteSan** | **PawnQuiet**      | **24.91 ns** | **0.049 ns** | **0.041 ns** | **0.0051** |      **32 B** |
| **WriteSan** | **Promotion**      | **17.65 ns** | **0.041 ns** | **0.038 ns** | **0.0051** |      **32 B** |
