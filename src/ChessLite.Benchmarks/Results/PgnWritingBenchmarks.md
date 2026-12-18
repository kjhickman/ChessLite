```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario             | Mean       | Error    | StdDev   | Gen0   | Allocated |
|--------- |--------------------- |-----------:|---------:|---------:|-------:|----------:|
| **WritePgn** | **Disam(...)nline [22]** |   **413.1 ns** |  **6.40 ns** |  **5.99 ns** | **0.0199** |     **392 B** |
| **WritePgn** | **LongGame**             | **1,996.5 ns** | **22.08 ns** | **20.65 ns** | **0.0632** |    **1280 B** |
| **WritePgn** | **LongG(...)ments [22]** | **3,619.7 ns** | **54.29 ns** | **50.79 ns** | **0.3538** |    **6920 B** |
| **WritePgn** | **ShortMainline**        |   **153.4 ns** |  **1.64 ns** |  **1.53 ns** | **0.0134** |     **256 B** |
