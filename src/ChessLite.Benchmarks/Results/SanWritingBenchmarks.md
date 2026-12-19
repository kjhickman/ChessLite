```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario       | Mean     | Error    | StdDev   | Gen0   | Allocated |
|--------- |--------------- |---------:|---------:|---------:|-------:|----------:|
| **WriteSan** | **Capture**        | **32.08 ns** | **0.220 ns** | **0.206 ns** | **0.0050** |      **32 B** |
| **WriteSan** | **Castle**         | **13.91 ns** | **0.053 ns** | **0.050 ns** | **0.0051** |      **32 B** |
| **WriteSan** | **Check**          | **49.93 ns** | **0.153 ns** | **0.135 ns** | **0.0050** |      **32 B** |
| **WriteSan** | **Checkmate**      | **61.67 ns** | **0.191 ns** | **0.170 ns** | **0.0049** |      **32 B** |
| **WriteSan** | **Disambiguation** | **27.80 ns** | **0.116 ns** | **0.103 ns** | **0.0050** |      **32 B** |
| **WriteSan** | **PawnQuiet**      | **25.16 ns** | **0.104 ns** | **0.097 ns** | **0.0050** |      **32 B** |
| **WriteSan** | **Promotion**      | **17.61 ns** | **0.085 ns** | **0.080 ns** | **0.0051** |      **32 B** |
