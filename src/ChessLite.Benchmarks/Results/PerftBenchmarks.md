```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method | Position             | Mean      | Error     | StdDev    | Allocated |
|------- |--------------------- |----------:|----------:|----------:|----------:|
| **Perft**  | **BishopAndPawnEndgame** | **27.199 ms** | **0.2949 ms** | **0.2614 ms** |         **-** |
| **Perft**  | **GeneralEndgame**       |  **9.285 ms** | **0.0474 ms** | **0.0396 ms** |         **-** |
| **Perft**  | **Kiwipete**             | **10.912 ms** | **0.0452 ms** | **0.0401 ms** |         **-** |
| **Perft**  | **RookAndPawnEndgame**   | **40.404 ms** | **0.2213 ms** | **0.1961 ms** |         **-** |
| **Perft**  | **StartingPosition**     | **14.484 ms** | **0.0849 ms** | **0.0794 ms** |         **-** |
