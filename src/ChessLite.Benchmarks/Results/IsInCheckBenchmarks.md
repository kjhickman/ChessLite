```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method    | Scenario    | Mean     | Error     | StdDev    | Allocated |
|---------- |------------ |---------:|----------:|----------:|----------:|
| **IsInCheck** | **KnightCheck** | **1.727 ns** | **0.0300 ns** | **0.0266 ns** |         **-** |
| **IsInCheck** | **NotInCheck**  | **2.782 ns** | **0.0547 ns** | **0.0711 ns** |         **-** |
| **IsInCheck** | **SliderCheck** | **2.105 ns** | **0.0305 ns** | **0.0254 ns** |         **-** |
