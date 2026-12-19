```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario             | Mean       | Error    | StdDev   | Gen0   | Allocated |
|--------- |--------------------- |-----------:|---------:|---------:|-------:|----------:|
| **WritePgn** | **Disam(...)nline [22]** |   **508.1 ns** |  **2.78 ns** |  **2.47 ns** | **0.0612** |     **392 B** |
| **WritePgn** | **LongGame**             | **2,408.9 ns** |  **6.51 ns** |  **5.78 ns** | **0.2019** |    **1280 B** |
| **WritePgn** | **LongG(...)ments [22]** | **4,210.7 ns** | **24.73 ns** | **23.13 ns** | **1.0927** |    **6920 B** |
| **WritePgn** | **ShortMainline**        |   **184.1 ns** |  **0.49 ns** |  **0.44 ns** | **0.0402** |     **256 B** |
