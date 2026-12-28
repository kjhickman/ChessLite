```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method       | Factory | Scenario            | Mean      | Error    | StdDev   | Allocated |
|------------- |-------- |-------------------- |----------:|---------:|---------:|----------:|
| **WriteEntries** | **Open**    | **CastleKingTakesRook** | **117.86 ns** | **0.122 ns** | **0.108 ns** |         **-** |
| **WriteEntries** | **Open**    | **NotInBook**           |  **52.62 ns** | **0.084 ns** | **0.070 ns** |         **-** |
| **WriteEntries** | **Open**    | **StartingPosition**    | **134.54 ns** | **0.259 ns** | **0.230 ns** |         **-** |
| **WriteEntries** | **Load**    | **CastleKingTakesRook** | **118.08 ns** | **0.159 ns** | **0.141 ns** |         **-** |
| **WriteEntries** | **Load**    | **NotInBook**           |  **53.07 ns** | **0.091 ns** | **0.085 ns** |         **-** |
| **WriteEntries** | **Load**    | **StartingPosition**    | **134.69 ns** | **0.183 ns** | **0.171 ns** |         **-** |
