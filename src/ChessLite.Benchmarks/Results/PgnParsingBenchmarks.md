```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method      | Scenario             | Mean       | Error    | StdDev   | Gen0   | Allocated |
|------------ |--------------------- |-----------:|---------:|---------:|-------:|----------:|
| **TryParsePgn** | **Annot(...)tions [23]** |   **375.5 ns** |  **7.29 ns** |  **7.48 ns** | **0.0509** |     **984 B** |
| **TryParsePgn** | **CommentedMainline**    |   **343.1 ns** |  **3.67 ns** |  **3.43 ns** | **0.0561** |    **1072 B** |
| **TryParsePgn** | **Disam(...)nline [22]** |   **708.6 ns** | **10.56 ns** |  **9.36 ns** | **0.0478** |     **920 B** |
| **TryParsePgn** | **FenTagStart**          |   **464.7 ns** |  **4.76 ns** |  **4.46 ns** | **0.0733** |    **1408 B** |
| **TryParsePgn** | **IllegalMoveMidGame**   |   **356.7 ns** |  **4.78 ns** |  **4.47 ns** |      **-** |         **-** |
| **TryParsePgn** | **LongGame**             | **3,426.4 ns** | **44.84 ns** | **39.75 ns** | **0.0825** |    **1608 B** |
| **TryParsePgn** | **ShortMainline**        |   **282.1 ns** |  **4.02 ns** |  **3.76 ns** | **0.0454** |     **864 B** |
| **TryParsePgn** | **UnterminatedComment**  |   **178.7 ns** |  **3.11 ns** |  **2.91 ns** |      **-** |         **-** |
