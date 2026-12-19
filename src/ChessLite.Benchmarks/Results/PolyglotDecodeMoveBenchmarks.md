```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method        | Scenario            | Mean      | Error     | StdDev    | Allocated |
|-------------- |-------------------- |----------:|----------:|----------:|----------:|
| **TryDecodeMove** | **CastleKingTakesRook** | **15.712 ns** | **0.0243 ns** | **0.0215 ns** |         **-** |
| **TryDecodeMove** | **IllegalMove**         |  **7.231 ns** | **0.0134 ns** | **0.0119 ns** |         **-** |
| **TryDecodeMove** | **Promotion**           |  **9.610 ns** | **0.0313 ns** | **0.0292 ns** |         **-** |
| **TryDecodeMove** | **QuietMove**           |  **8.691 ns** | **0.1350 ns** | **0.1262 ns** |         **-** |
