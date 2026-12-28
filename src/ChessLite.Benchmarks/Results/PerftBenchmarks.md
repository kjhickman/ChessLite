```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method | Position             | Mean      | Error     | StdDev    | Allocated |
|------- |--------------------- |----------:|----------:|----------:|----------:|
| **Perft**  | **BishopAndPawnEndgame** | **26.174 ms** | **0.0618 ms** | **0.0548 ms** |         **-** |
| **Perft**  | **GeneralEndgame**       |  **9.065 ms** | **0.0143 ms** | **0.0133 ms** |         **-** |
| **Perft**  | **Kiwipete**             | **10.572 ms** | **0.0229 ms** | **0.0214 ms** |         **-** |
| **Perft**  | **RookAndPawnEndgame**   | **39.324 ms** | **0.0811 ms** | **0.0677 ms** |         **-** |
| **Perft**  | **StartingPosition**     | **14.600 ms** | **0.0219 ms** | **0.0183 ms** |         **-** |
