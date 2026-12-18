```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method            | Scenario       | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------ |--------------- |-----------:|---------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| **ReadHeaders**       | **EngineComments** | **1,430.7 ns** | **18.81 ns** | **16.67 ns** |  **1.00** |    **0.00** | **0.2159** | **0.0057** |      **4 KB** |        **1.00** |
| ReadAndParseGames | EngineComments | 2,977.5 ns | 46.59 ns | 43.58 ns |  2.08 |    0.04 | 0.3333 | 0.0104 |   6.29 KB |        1.57 |
|                   |                |            |          |          |       |         |        |        |           |             |
| **ReadHeaders**       | **FenTag**         |   **850.5 ns** |  **9.25 ns** |  **8.66 ns** |  **1.00** |    **0.00** | **0.0855** | **0.0033** |    **1.6 KB** |        **1.00** |
| ReadAndParseGames | FenTag         | 1,717.2 ns | 17.73 ns | 14.81 ns |  2.02 |    0.03 | 0.1458 |      - |   2.71 KB |        1.70 |
|                   |                |            |          |          |       |         |        |        |           |             |
| **ReadHeaders**       | **LongGames**      | **1,516.4 ns** | **11.82 ns** | **10.48 ns** |  **1.00** |    **0.00** | **0.1534** | **0.0057** |   **2.88 KB** |        **1.00** |
| ReadAndParseGames | LongGames      | 4,374.4 ns | 80.96 ns | 75.73 ns |  2.88 |    0.05 | 0.2031 |      - |   3.79 KB |        1.31 |
|                   |                |            |          |          |       |         |        |        |           |             |
| **ReadHeaders**       | **ShortGames**     |   **798.8 ns** |  **9.74 ns** |  **8.63 ns** |  **1.00** |    **0.00** | **0.0781** |      **-** |   **1.45 KB** |        **1.00** |
| ReadAndParseGames | ShortGames     | 1,723.4 ns | 33.37 ns | 38.43 ns |  2.16 |    0.05 | 0.1125 |      - |   2.15 KB |        1.48 |
