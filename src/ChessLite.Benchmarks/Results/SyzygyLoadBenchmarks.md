```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method | Layout               | Mean       | Error    | StdDev   | Gen0     | Gen1    | Gen2    | Allocated  |
|------- |--------------------- |-----------:|---------:|---------:|---------:|--------:|--------:|-----------:|
| **Load**   | **FiveP(...)ctory [24]** |   **269.2 μs** |  **5.37 μs** |  **5.02 μs** |  **21.1864** |  **8.4746** |       **-** |  **398.24 KB** |
| **Load**   | **Seven(...)ctory [25]** | **2,220.8 μs** | **44.15 μs** | **50.84 μs** | **117.1875** | **85.9375** | **54.6875** | **1961.47 KB** |
| **Load**   | **Seven(...)ories [28]** | **2,655.1 μs** | **49.05 μs** | **60.23 μs** | **107.1429** | **98.2143** | **44.6429** | **2025.33 KB** |
