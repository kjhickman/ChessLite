```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method | Layout               | Mean        | Error     | StdDev    | Gen0     | Gen1     | Gen2    | Allocated  |
|------- |--------------------- |------------:|----------:|----------:|---------:|---------:|--------:|-----------:|
| **Load**   | **FiveP(...)ctory [24]** |    **895.9 μs** |  **23.12 μs** |  **34.60 μs** |  **62.5000** |   **3.2895** |       **-** |  **400.42 KB** |
| **Load**   | **Seven(...)ctory [25]** | **10,349.4 μs** | **457.10 μs** | **684.16 μs** | **312.5000** | **187.5000** | **62.5000** | **1969.61 KB** |
| **Load**   | **Seven(...)ories [28]** | **10,052.2 μs** | **202.89 μs** | **297.40 μs** | **343.7500** | **250.0000** | **93.7500** | **2047.17 KB** |
