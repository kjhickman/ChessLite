```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method | Position             | Mean      | Error     | StdDev    | Allocated |
|------- |--------------------- |----------:|----------:|----------:|----------:|
| **Perft**  | **BishopAndPawnEndgame** | **22.486 ms** | **0.3579 ms** | **0.3348 ms** |         **-** |
| **Perft**  | **GeneralEndgame**       |  **7.985 ms** | **0.1050 ms** | **0.0931 ms** |         **-** |
| **Perft**  | **Kiwipete**             |  **9.028 ms** | **0.1277 ms** | **0.1194 ms** |         **-** |
| **Perft**  | **RookAndPawnEndgame**   | **34.521 ms** | **0.5175 ms** | **0.4841 ms** |         **-** |
| **Perft**  | **StartingPosition**     | **12.552 ms** | **0.1147 ms** | **0.1073 ms** |         **-** |
