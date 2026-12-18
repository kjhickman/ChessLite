```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method              | Scenario       | Mean     | Error     | StdDev    | Allocated |
|-------------------- |--------------- |---------:|----------:|----------:|----------:|
| **MakeNullMoveAndUndo** | **LegalEnPassant** | **5.633 ns** | **0.0662 ns** | **0.0619 ns** |         **-** |
| **MakeNullMoveAndUndo** | **NoEnPassant**    | **5.454 ns** | **0.0665 ns** | **0.0622 ns** |         **-** |
