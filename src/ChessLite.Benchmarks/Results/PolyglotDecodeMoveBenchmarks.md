```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method        | Scenario            | Mean      | Error     | StdDev    | Allocated |
|-------------- |-------------------- |----------:|----------:|----------:|----------:|
| **TryDecodeMove** | **CastleKingTakesRook** | **15.606 ns** | **0.0305 ns** | **0.0271 ns** |         **-** |
| **TryDecodeMove** | **IllegalMove**         | **14.105 ns** | **0.0285 ns** | **0.0252 ns** |         **-** |
| **TryDecodeMove** | **Promotion**           |  **9.573 ns** | **0.0198 ns** | **0.0165 ns** |         **-** |
| **TryDecodeMove** | **QuietMove**           |  **8.507 ns** | **0.0135 ns** | **0.0120 ns** |         **-** |
