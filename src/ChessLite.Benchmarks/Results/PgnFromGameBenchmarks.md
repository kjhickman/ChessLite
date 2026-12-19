```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario          | Mean       | Error    | StdDev   | Gen0   | Allocated |
|--------- |------------------ |-----------:|---------:|---------:|-------:|----------:|
| **FromGame** | **CommentedLongGame** | **1,245.9 ns** | **19.70 ns** | **17.46 ns** | **0.3323** |   **2.04 KB** |
| **FromGame** | **LongGame**          |   **726.6 ns** |  **2.63 ns** |  **2.46 ns** | **0.2129** |   **1.31 KB** |
