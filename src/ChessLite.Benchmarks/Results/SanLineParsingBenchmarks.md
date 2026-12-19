```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method       | Scenario | Mean       | Error    | StdDev  | Gen0   | Allocated |
|------------- |--------- |-----------:|---------:|--------:|-------:|----------:|
| **ParseSanLine** | **LongGame** | **3,604.8 ns** | **11.85 ns** | **9.90 ns** | **0.0580** |     **376 B** |
| **ParseSanLine** | **Pv8**      |   **328.9 ns** |  **0.90 ns** | **0.80 ns** | **0.0080** |      **56 B** |
