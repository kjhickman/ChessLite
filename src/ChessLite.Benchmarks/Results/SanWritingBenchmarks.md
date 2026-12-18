```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario       | Mean     | Error    | StdDev   | Gen0   | Allocated |
|--------- |--------------- |---------:|---------:|---------:|-------:|----------:|
| **WriteSan** | **Capture**        | **19.02 ns** | **0.221 ns** | **0.207 ns** | **0.0016** |      **32 B** |
| **WriteSan** | **Castle**         | **12.65 ns** | **0.194 ns** | **0.181 ns** | **0.0017** |      **32 B** |
| **WriteSan** | **Check**          | **40.25 ns** | **0.545 ns** | **0.510 ns** | **0.0016** |      **32 B** |
| **WriteSan** | **Checkmate**      | **49.02 ns** | **0.518 ns** | **0.459 ns** | **0.0016** |      **32 B** |
| **WriteSan** | **Disambiguation** | **22.78 ns** | **0.414 ns** | **0.387 ns** | **0.0017** |      **32 B** |
| **WriteSan** | **PawnQuiet**      | **13.15 ns** | **0.110 ns** | **0.098 ns** | **0.0017** |      **32 B** |
| **WriteSan** | **Promotion**      | **13.50 ns** | **0.148 ns** | **0.131 ns** | **0.0017** |      **32 B** |
