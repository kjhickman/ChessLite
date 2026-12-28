```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method    | Scenario    | Mean     | Error     | StdDev    | Allocated |
|---------- |------------ |---------:|----------:|----------:|----------:|
| **IsInCheck** | **KnightCheck** | **1.916 ns** | **0.0016 ns** | **0.0012 ns** |         **-** |
| **IsInCheck** | **NotInCheck**  | **3.524 ns** | **0.0051 ns** | **0.0045 ns** |         **-** |
| **IsInCheck** | **SliderCheck** | **2.770 ns** | **0.0047 ns** | **0.0042 ns** |         **-** |
