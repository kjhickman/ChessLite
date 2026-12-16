```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method     | OutcomeScenario      | Mean      | Error     | StdDev    | Allocated |
|----------- |--------------------- |----------:|----------:|----------:|----------:|
| **GetOutcome** | **Checkmate**            | **20.800 ns** | **0.2983 ns** | **0.2644 ns** |         **-** |
| **GetOutcome** | **FivefoldRepetition**   | **10.188 ns** | **0.0913 ns** | **0.0854 ns** |         **-** |
| **GetOutcome** | **InsufficientMaterial** |  **2.744 ns** | **0.0190 ns** | **0.0168 ns** |         **-** |
| **GetOutcome** | **Midgame**              |  **7.963 ns** | **0.0910 ns** | **0.0851 ns** |         **-** |
| **GetOutcome** | **SeventyFiveMoveRule**  |  **7.309 ns** | **0.0607 ns** | **0.0538 ns** |         **-** |
| **GetOutcome** | **Stalemate**            | **10.428 ns** | **0.4108 ns** | **0.6149 ns** |         **-** |
| **GetOutcome** | **StartingPosition**     |  **8.176 ns** | **0.0673 ns** | **0.0597 ns** |         **-** |
