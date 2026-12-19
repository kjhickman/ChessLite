```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method      | Scenario             | Mean       | Error    | StdDev   | Gen0   | Allocated |
|------------ |--------------------- |-----------:|---------:|---------:|-------:|----------:|
| **TryParsePgn** | **Annot(...)tions [23]** |   **367.9 ns** |  **2.39 ns** |  **2.11 ns** | **0.1563** |     **984 B** |
| **TryParsePgn** | **CommentedMainline**    |   **361.3 ns** |  **6.49 ns** |  **5.75 ns** | **0.1701** |    **1072 B** |
| **TryParsePgn** | **Disam(...)nline [22]** |   **832.9 ns** |  **3.88 ns** |  **3.44 ns** | **0.1440** |     **920 B** |
| **TryParsePgn** | **FenTagStart**          |   **468.4 ns** |  **4.00 ns** |  **3.55 ns** | **0.2234** |    **1408 B** |
| **TryParsePgn** | **IllegalMoveMidGame**   |   **469.1 ns** |  **2.58 ns** |  **2.41 ns** |      **-** |         **-** |
| **TryParsePgn** | **LongGame**             | **4,142.2 ns** | **21.26 ns** | **18.85 ns** | **0.2461** |    **1608 B** |
| **TryParsePgn** | **ShortMainline**        |   **294.7 ns** |  **3.49 ns** |  **3.26 ns** | **0.1367** |     **864 B** |
| **TryParsePgn** | **UnterminatedComment**  |   **235.5 ns** |  **2.03 ns** |  **1.90 ns** |      **-** |         **-** |
