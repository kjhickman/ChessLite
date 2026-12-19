```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method              | Scenario       | Mean     | Error     | StdDev    | Allocated |
|-------------------- |--------------- |---------:|----------:|----------:|----------:|
| **MakeNullMoveAndUndo** | **LegalEnPassant** | **7.938 ns** | **0.1426 ns** | **0.1264 ns** |         **-** |
| **MakeNullMoveAndUndo** | **NoEnPassant**    | **7.279 ns** | **0.0263 ns** | **0.0233 ns** |         **-** |
