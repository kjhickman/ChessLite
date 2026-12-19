```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method     | OutcomeScenario      | Mean      | Error     | StdDev    | Allocated |
|----------- |--------------------- |----------:|----------:|----------:|----------:|
| **GetOutcome** | **Checkmate**            | **29.005 ns** | **0.0918 ns** | **0.0858 ns** |         **-** |
| **GetOutcome** | **FivefoldRepetition**   | **14.954 ns** | **0.0532 ns** | **0.0472 ns** |         **-** |
| **GetOutcome** | **InsufficientMaterial** |  **3.254 ns** | **0.0172 ns** | **0.0153 ns** |         **-** |
| **GetOutcome** | **Midgame**              | **10.916 ns** | **0.0446 ns** | **0.0395 ns** |         **-** |
| **GetOutcome** | **SeventyFiveMoveRule**  | **10.831 ns** | **0.0249 ns** | **0.0208 ns** |         **-** |
| **GetOutcome** | **Stalemate**            | **13.945 ns** | **0.0360 ns** | **0.0336 ns** |         **-** |
| **GetOutcome** | **StartingPosition**     | **11.033 ns** | **0.0820 ns** | **0.0767 ns** |         **-** |
