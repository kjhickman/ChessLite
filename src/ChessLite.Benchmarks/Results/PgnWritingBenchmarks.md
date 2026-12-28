```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario             | Mean       | Error   | StdDev  | Gen0   | Allocated |
|--------- |--------------------- |-----------:|--------:|--------:|-------:|----------:|
| **WritePgn** | **Disam(...)nline [22]** |   **504.3 ns** | **1.05 ns** | **0.99 ns** | **0.0623** |     **392 B** |
| **WritePgn** | **LongGame**             | **2,408.9 ns** | **4.74 ns** | **4.43 ns** | **0.2023** |    **1280 B** |
| **WritePgn** | **LongG(...)ments [22]** | **4,202.6 ns** | **8.36 ns** | **7.41 ns** | **1.0938** |    **6920 B** |
| **WritePgn** | **ShortMainline**        |   **186.0 ns** | **0.38 ns** | **0.36 ns** | **0.0408** |     **256 B** |
