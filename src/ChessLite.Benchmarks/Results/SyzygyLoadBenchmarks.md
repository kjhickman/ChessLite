```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method | Layout               | Mean       | Error    | StdDev   | Gen0     | Gen1    | Gen2    | Allocated  |
|------- |--------------------- |-----------:|---------:|---------:|---------:|--------:|--------:|-----------:|
| **Load**   | **FiveP(...)ctory [24]** |   **344.7 μs** |  **6.47 μs** |  **6.64 μs** |  **20.3804** |  **8.1522** |       **-** |   **375.5 KB** |
| **Load**   | **Seven(...)ctory [25]** | **4,033.5 μs** | **57.02 μs** | **50.54 μs** | **109.3750** | **78.1250** | **46.8750** | **1709.65 KB** |
| **Load**   | **Seven(...)ories [28]** | **4,545.4 μs** | **51.44 μs** | **48.11 μs** |  **93.7500** | **78.1250** | **31.2500** |    **1787 KB** |
