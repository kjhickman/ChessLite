```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario          | Mean       | Error    | StdDev   | Gen0   | Allocated |
|--------- |------------------ |-----------:|---------:|---------:|-------:|----------:|
| **FromGame** | **CommentedLongGame** | **1,071.1 ns** | **12.24 ns** | **11.45 ns** | **0.1069** |   **2.04 KB** |
| **FromGame** | **LongGame**          |   **696.8 ns** |  **5.69 ns** |  **5.05 ns** | **0.0694** |   **1.31 KB** |
