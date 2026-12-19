```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method     | Scenario        | Mean     | Error     | StdDev    | Allocated |
|----------- |---------------- |---------:|----------:|----------:|----------:|
| **GivesCheck** | **CastleCheck**     | **6.224 ns** | **0.0116 ns** | **0.0091 ns** |         **-** |
| **GivesCheck** | **DiscoveredCheck** | **5.665 ns** | **0.0136 ns** | **0.0128 ns** |         **-** |
| **GivesCheck** | **EnPassantCheck**  | **5.647 ns** | **0.0182 ns** | **0.0142 ns** |         **-** |
| **GivesCheck** | **KnightCheck**     | **4.658 ns** | **0.0085 ns** | **0.0075 ns** |         **-** |
| **GivesCheck** | **NoCheck**         | **6.309 ns** | **0.0141 ns** | **0.0110 ns** |         **-** |
