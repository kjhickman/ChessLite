```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method       | Scenario | Mean       | Error    | StdDev   | Gen0   | Allocated |
|------------- |--------- |-----------:|---------:|---------:|-------:|----------:|
| **WriteSanLine** | **LongGame** | **1,738.7 ns** | **26.17 ns** | **24.48 ns** | **0.0556** |    **1088 B** |
| **WriteSanLine** | **Pv8**      |   **162.9 ns** |  **2.46 ns** |  **2.30 ns** | **0.0052** |     **104 B** |
