```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method      | Scenario             | Mean       | Error    | StdDev   | Gen0   | Allocated |
|------------ |--------------------- |-----------:|---------:|---------:|-------:|----------:|
| **TryParsePgn** | **Annot(...)tions [23]** |   **274.0 ns** |  **3.87 ns** |  **3.43 ns** | **0.0523** |     **984 B** |
| **TryParsePgn** | **CommentedMainline**    |   **248.4 ns** |  **3.74 ns** |  **3.49 ns** | **0.0566** |    **1072 B** |
| **TryParsePgn** | **Disam(...)nline [22]** |   **632.4 ns** | **12.03 ns** | **14.77 ns** | **0.0475** |     **920 B** |
| **TryParsePgn** | **FenTagStart**          |   **347.4 ns** |  **6.51 ns** |  **6.40 ns** | **0.0740** |    **1408 B** |
| **TryParsePgn** | **IllegalMoveMidGame**   |   **331.6 ns** |  **6.14 ns** |  **6.03 ns** |      **-** |         **-** |
| **TryParsePgn** | **LongGame**             | **3,058.5 ns** | **49.76 ns** | **46.54 ns** | **0.0852** |    **1608 B** |
| **TryParsePgn** | **ShortMainline**        |   **240.3 ns** | **10.16 ns** | **15.21 ns** | **0.0455** |     **864 B** |
| **TryParsePgn** | **UnterminatedComment**  |   **161.7 ns** |  **1.21 ns** |  **0.95 ns** |      **-** |         **-** |
