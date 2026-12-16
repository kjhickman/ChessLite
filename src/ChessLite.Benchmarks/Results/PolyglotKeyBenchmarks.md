```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method | Scenario           | Mean     | Error    | StdDev   | Allocated |
|------- |------------------- |---------:|---------:|---------:|----------:|
| **Key**    | **CastlingMiddlegame** | **16.15 ns** | **0.103 ns** | **0.086 ns** |         **-** |
| **Key**    | **EnPassant**          | **22.48 ns** | **0.303 ns** | **0.253 ns** |         **-** |
| **Key**    | **Endgame**            | **12.64 ns** | **0.250 ns** | **0.268 ns** |         **-** |
| **Key**    | **StartingPosition**   | **21.09 ns** | **0.397 ns** | **0.371 ns** |         **-** |
