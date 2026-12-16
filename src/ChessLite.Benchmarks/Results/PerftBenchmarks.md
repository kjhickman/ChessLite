```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method | Position             | Mean      | Error     | StdDev    | Allocated |
|------- |--------------------- |----------:|----------:|----------:|----------:|
| **Perft**  | **BishopAndPawnEndgame** | **21.089 ms** | **0.2097 ms** | **0.1751 ms** |         **-** |
| **Perft**  | **GeneralEndgame**       |  **8.259 ms** | **0.5180 ms** | **0.7753 ms** |         **-** |
| **Perft**  | **Kiwipete**             |  **8.466 ms** | **0.1078 ms** | **0.1008 ms** |         **-** |
| **Perft**  | **RookAndPawnEndgame**   | **32.026 ms** | **0.3335 ms** | **0.2956 ms** |         **-** |
| **Perft**  | **StartingPosition**     | **11.577 ms** | **0.1466 ms** | **0.1371 ms** |         **-** |
