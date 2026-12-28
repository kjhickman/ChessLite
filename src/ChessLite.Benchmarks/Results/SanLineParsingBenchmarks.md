```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method       | Scenario | Mean       | Error   | StdDev  | Gen0   | Allocated |
|------------- |--------- |-----------:|--------:|--------:|-------:|----------:|
| **ParseSanLine** | **LongGame** | **3,630.3 ns** | **3.51 ns** | **2.93 ns** | **0.0582** |     **376 B** |
| **ParseSanLine** | **Pv8**      |   **331.1 ns** | **0.87 ns** | **0.77 ns** | **0.0080** |      **56 B** |
