```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario        | Mean     | Error   | StdDev  | Gen0   | Allocated |
|--------- |---------------- |---------:|--------:|--------:|-------:|----------:|
| **ParseEpd** | **BestMoveAndId**   | **357.9 ns** | **2.88 ns** | **2.55 ns** | **0.1323** |     **832 B** |
| **ParseEpd** | **ClockOperations** | **356.1 ns** | **2.21 ns** | **1.96 ns** | **0.1313** |     **824 B** |
| **ParseEpd** | **Malformed**       | **147.5 ns** | **0.89 ns** | **0.75 ns** |      **-** |         **-** |
| **ParseEpd** | **NoOperations**    | **226.5 ns** | **4.19 ns** | **5.45 ns** | **0.0799** |     **504 B** |
