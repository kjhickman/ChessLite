```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario             | Mean       | Error     | StdDev    | Gen0   | Allocated |
|--------- |--------------------- |-----------:|----------:|----------:|-------:|----------:|
| **WritePgn** | **Disam(...)nline [22]** |   **364.3 ns** |   **5.53 ns** |   **5.17 ns** | **0.0205** |     **392 B** |
| **WritePgn** | **LongGame**             | **1,810.3 ns** |  **34.58 ns** |  **37.00 ns** | **0.0634** |    **1280 B** |
| **WritePgn** | **LongG(...)ments [22]** | **3,316.8 ns** | **192.23 ns** | **287.72 ns** | **0.3601** |    **6920 B** |
| **WritePgn** | **ShortMainline**        |   **121.5 ns** |   **1.53 ns** |   **1.36 ns** | **0.0131** |     **256 B** |
