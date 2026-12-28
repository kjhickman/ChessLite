```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario        | Mean     | Error   | StdDev  | Gen0   | Allocated |
|--------- |---------------- |---------:|--------:|--------:|-------:|----------:|
| **ParseEpd** | **BestMoveAndId**   | **355.4 ns** | **1.14 ns** | **1.02 ns** | **0.1321** |     **832 B** |
| **ParseEpd** | **ClockOperations** | **353.9 ns** | **0.93 ns** | **0.87 ns** | **0.1313** |     **824 B** |
| **ParseEpd** | **Malformed**       | **143.5 ns** | **1.35 ns** | **1.26 ns** |      **-** |         **-** |
| **ParseEpd** | **NoOperations**    | **220.8 ns** | **1.25 ns** | **1.17 ns** | **0.0797** |     **504 B** |
