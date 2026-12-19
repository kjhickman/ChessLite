```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method            | Scenario       | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------ |--------------- |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| **ReadHeaders**       | **EngineComments** | **1.692 μs** | **0.0259 μs** | **0.0216 μs** |  **1.00** |    **0.00** | **0.6500** | **0.0250** |      **4 KB** |        **1.00** |
| ReadAndParseGames | EngineComments | 3.169 μs | 0.0582 μs | 0.0516 μs |  1.87 |    0.04 | 1.0250 | 0.0375 |   6.29 KB |        1.57 |
|                   |                |          |           |           |       |         |        |        |           |             |
| **ReadHeaders**       | **FenTag**         | **1.035 μs** | **0.0057 μs** | **0.0053 μs** |  **1.00** |    **0.00** | **0.2583** | **0.0083** |    **1.6 KB** |        **1.00** |
| ReadAndParseGames | FenTag         | 1.854 μs | 0.0305 μs | 0.0238 μs |  1.79 |    0.02 | 0.4375 | 0.0139 |   2.71 KB |        1.69 |
|                   |                |          |           |           |       |         |        |        |           |             |
| **ReadHeaders**       | **LongGames**      | **2.100 μs** | **0.0368 μs** | **0.0504 μs** |  **1.00** |    **0.00** | **0.4643** | **0.0179** |   **2.88 KB** |        **1.00** |
| ReadAndParseGames | LongGames      | 5.132 μs | 0.0180 μs | 0.0159 μs |  2.44 |    0.06 | 0.6094 | 0.0156 |   3.79 KB |        1.31 |
|                   |                |          |           |           |       |         |        |        |           |             |
| **ReadHeaders**       | **ShortGames**     | **1.042 μs** | **0.0071 μs** | **0.0067 μs** |  **1.00** |    **0.00** | **0.2333** | **0.0083** |   **1.45 KB** |        **1.00** |
| ReadAndParseGames | ShortGames     | 1.935 μs | 0.0135 μs | 0.0126 μs |  1.86 |    0.02 | 0.3438 | 0.0078 |   2.15 KB |        1.48 |
