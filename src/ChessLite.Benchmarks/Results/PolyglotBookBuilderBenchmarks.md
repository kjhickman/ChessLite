```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method                | Mean      | Error     | StdDev    | Gen0    | Gen1   | Allocated |
|---------------------- |----------:|----------:|----------:|--------:|-------:|----------:|
| AddGameAlreadyInBook  |  3.782 μs | 0.0152 μs | 0.0135 μs |       - |      - |         - |
| WriteEveryMoveOfAGame | 88.893 μs | 1.1647 μs | 1.0895 μs | 14.5597 | 1.0653 |   93088 B |
