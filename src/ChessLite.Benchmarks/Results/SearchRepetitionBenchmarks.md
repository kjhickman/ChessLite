```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method             | Scenario | Mean      | Error     | StdDev    | Allocated |
|------------------- |--------- |----------:|----------:|----------:|----------:|
| **IsSearchRepetition** | **Hit**      |  **2.178 ns** | **0.0024 ns** | **0.0021 ns** |         **-** |
| **IsSearchRepetition** | **Miss100**  | **28.984 ns** | **0.2722 ns** | **0.2546 ns** |         **-** |
| **IsSearchRepetition** | **Miss20**   |  **5.324 ns** | **0.0076 ns** | **0.0067 ns** |         **-** |
