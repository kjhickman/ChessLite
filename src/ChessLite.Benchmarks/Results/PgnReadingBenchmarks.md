```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method            | Scenario       | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------ |--------------- |-----------:|---------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| **ReadHeaders**       | **EngineComments** | **1,068.3 ns** | **17.35 ns** | **14.49 ns** |  **1.00** |    **0.00** | **0.2143** | **0.0089** |      **4 KB** |        **1.00** |
| ReadAndParseGames | EngineComments | 2,277.8 ns | 34.16 ns | 30.28 ns |  2.13 |    0.04 | 0.3393 | 0.0089 |   6.29 KB |        1.57 |
|                   |                |            |          |          |       |         |        |        |           |             |
| **ReadHeaders**       | **FenTag**         |   **675.7 ns** | **13.05 ns** | **11.57 ns** |  **1.00** |    **0.00** | **0.0842** | **0.0027** |    **1.6 KB** |        **1.00** |
| ReadAndParseGames | FenTag         | 1,376.8 ns | 26.13 ns | 33.05 ns |  2.04 |    0.06 | 0.1458 | 0.0052 |   2.71 KB |        1.70 |
|                   |                |            |          |          |       |         |        |        |           |             |
| **ReadHeaders**       | **LongGames**      | **1,356.0 ns** | **19.82 ns** | **17.57 ns** |  **1.00** |    **0.00** | **0.1563** | **0.0052** |   **2.88 KB** |        **1.00** |
| ReadAndParseGames | LongGames      | 3,838.0 ns | 63.50 ns | 62.37 ns |  2.83 |    0.06 | 0.2031 |      - |   3.79 KB |        1.31 |
|                   |                |            |          |          |       |         |        |        |           |             |
| **ReadHeaders**       | **ShortGames**     |   **677.4 ns** | **12.56 ns** | **15.42 ns** |  **1.00** |    **0.00** | **0.0781** | **0.0026** |   **1.45 KB** |        **1.00** |
| ReadAndParseGames | ShortGames     | 1,446.1 ns | 20.54 ns | 18.21 ns |  2.14 |    0.05 | 0.1136 |      - |   2.15 KB |        1.48 |
