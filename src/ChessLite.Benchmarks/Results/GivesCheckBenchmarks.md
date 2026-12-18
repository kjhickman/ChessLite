```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method     | Scenario        | Mean     | Error     | StdDev    | Allocated |
|----------- |---------------- |---------:|----------:|----------:|----------:|
| **GivesCheck** | **CastleCheck**     | **5.597 ns** | **0.0714 ns** | **0.0668 ns** |         **-** |
| **GivesCheck** | **DiscoveredCheck** | **5.079 ns** | **0.0707 ns** | **0.0662 ns** |         **-** |
| **GivesCheck** | **EnPassantCheck**  | **5.272 ns** | **0.0423 ns** | **0.0353 ns** |         **-** |
| **GivesCheck** | **KnightCheck**     | **4.111 ns** | **0.0732 ns** | **0.0685 ns** |         **-** |
| **GivesCheck** | **NoCheck**         | **5.634 ns** | **0.0482 ns** | **0.0451 ns** |         **-** |
