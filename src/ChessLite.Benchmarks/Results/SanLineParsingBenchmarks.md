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
| **ParseSanLine** | **LongGame** | **2,901.9 ns** | **55.15 ns** | **51.59 ns** | **0.0115** |     **376 B** |
| **ParseSanLine** | **Pv8**      |   **257.4 ns** |  **4.89 ns** |  **4.58 ns** | **0.0020** |      **56 B** |
