```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method     | Scenario        | Mean     | Error     | StdDev    | Allocated |
|----------- |---------------- |---------:|----------:|----------:|----------:|
| **GivesCheck** | **CastleCheck**     | **5.284 ns** | **0.0614 ns** | **0.0575 ns** |         **-** |
| **GivesCheck** | **DiscoveredCheck** | **4.826 ns** | **0.0381 ns** | **0.0356 ns** |         **-** |
| **GivesCheck** | **EnPassantCheck**  | **5.453 ns** | **0.2335 ns** | **0.3495 ns** |         **-** |
| **GivesCheck** | **KnightCheck**     | **4.651 ns** | **0.1597 ns** | **0.2390 ns** |         **-** |
| **GivesCheck** | **NoCheck**         | **5.542 ns** | **0.0719 ns** | **0.0601 ns** |         **-** |
