```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method            | Scenario       | Mean     | Error     | StdDev    | Ratio | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------ |--------------- |---------:|----------:|----------:|------:|-------:|-------:|----------:|------------:|
| **ReadHeaders**       | **EngineComments** | **1.655 μs** | **0.0027 μs** | **0.0024 μs** |  **1.00** | **0.6500** | **0.0250** |      **4 KB** |        **1.00** |
| ReadAndParseGames | EngineComments | 3.096 μs | 0.0035 μs | 0.0031 μs |  1.87 | 1.0250 | 0.0375 |   6.29 KB |        1.57 |
|                   |                |          |           |           |       |        |        |           |             |
| **ReadHeaders**       | **FenTag**         | **1.027 μs** | **0.0013 μs** | **0.0011 μs** |  **1.00** | **0.2578** | **0.0078** |    **1.6 KB** |        **1.00** |
| ReadAndParseGames | FenTag         | 1.792 μs | 0.0041 μs | 0.0039 μs |  1.75 | 0.4375 | 0.0139 |   2.71 KB |        1.70 |
|                   |                |          |           |           |       |        |        |           |             |
| **ReadHeaders**       | **LongGames**      | **2.044 μs** | **0.0038 μs** | **0.0033 μs** |  **1.00** | **0.4688** | **0.0156** |   **2.88 KB** |        **1.00** |
| ReadAndParseGames | LongGames      | 5.168 μs | 0.0102 μs | 0.0096 μs |  2.53 | 0.6042 | 0.0208 |   3.79 KB |        1.31 |
|                   |                |          |           |           |       |        |        |           |             |
| **ReadHeaders**       | **ShortGames**     | **1.030 μs** | **0.0018 μs** | **0.0017 μs** |  **1.00** | **0.2344** | **0.0078** |   **1.45 KB** |        **1.00** |
| ReadAndParseGames | ShortGames     | 1.931 μs | 0.0038 μs | 0.0031 μs |  1.88 | 0.3472 | 0.0069 |   2.15 KB |        1.48 |
