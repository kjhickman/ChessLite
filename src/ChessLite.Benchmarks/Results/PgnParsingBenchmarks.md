```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method      | Scenario             | Mean       | Error    | StdDev  | Gen0   | Allocated |
|------------ |--------------------- |-----------:|---------:|--------:|-------:|----------:|
| **TryParsePgn** | **Annot(...)tions [23]** |   **365.9 ns** |  **1.79 ns** | **1.67 ns** | **0.1563** |     **984 B** |
| **TryParsePgn** | **CommentedMainline**    |   **349.6 ns** |  **1.07 ns** | **0.95 ns** | **0.1701** |    **1072 B** |
| **TryParsePgn** | **Disam(...)nline [22]** |   **828.2 ns** |  **2.14 ns** | **1.90 ns** | **0.1453** |     **920 B** |
| **TryParsePgn** | **FenTagStart**          |   **470.6 ns** |  **1.55 ns** | **1.29 ns** | **0.2238** |    **1408 B** |
| **TryParsePgn** | **IllegalMoveMidGame**   |   **468.3 ns** |  **1.38 ns** | **1.29 ns** |      **-** |         **-** |
| **TryParsePgn** | **LongGame**             | **4,088.8 ns** | **10.29 ns** | **9.63 ns** | **0.2453** |    **1608 B** |
| **TryParsePgn** | **ShortMainline**        |   **286.9 ns** |  **1.02 ns** | **0.96 ns** | **0.1375** |     **864 B** |
| **TryParsePgn** | **UnterminatedComment**  |   **232.4 ns** |  **0.69 ns** | **0.65 ns** |      **-** |         **-** |
