```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario       | Mean     | Error     | StdDev    | Gen0   | Allocated |
|--------- |--------------- |---------:|----------:|----------:|-------:|----------:|
| **WriteUci** | **Chess960Castle** | **8.586 ns** | **0.0165 ns** | **0.0154 ns** | **0.0051** |      **32 B** |
| **WriteUci** | **Promotion**      | **8.343 ns** | **0.0368 ns** | **0.0308 ns** | **0.0051** |      **32 B** |
| **WriteUci** | **QuietMove**      | **8.173 ns** | **0.0213 ns** | **0.0199 ns** | **0.0051** |      **32 B** |
