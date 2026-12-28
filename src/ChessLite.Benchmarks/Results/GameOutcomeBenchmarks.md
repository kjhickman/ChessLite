```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method     | OutcomeScenario      | Mean      | Error     | StdDev    | Allocated |
|----------- |--------------------- |----------:|----------:|----------:|----------:|
| **GetOutcome** | **Checkmate**            | **28.625 ns** | **0.0621 ns** | **0.0551 ns** |         **-** |
| **GetOutcome** | **FivefoldRepetition**   | **14.665 ns** | **0.0226 ns** | **0.0211 ns** |         **-** |
| **GetOutcome** | **InsufficientMaterial** |  **3.166 ns** | **0.0073 ns** | **0.0068 ns** |         **-** |
| **GetOutcome** | **Midgame**              | **10.796 ns** | **0.0162 ns** | **0.0143 ns** |         **-** |
| **GetOutcome** | **SeventyFiveMoveRule**  | **10.616 ns** | **0.0207 ns** | **0.0173 ns** |         **-** |
| **GetOutcome** | **Stalemate**            | **13.647 ns** | **0.0301 ns** | **0.0282 ns** |         **-** |
| **GetOutcome** | **StartingPosition**     | **10.795 ns** | **0.0228 ns** | **0.0213 ns** |         **-** |
