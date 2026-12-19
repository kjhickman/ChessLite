```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method       | Factory | Scenario            | Mean      | Error    | StdDev   | Allocated |
|------------- |-------- |-------------------- |----------:|---------:|---------:|----------:|
| **WriteEntries** | **Open**    | **CastleKingTakesRook** | **115.86 ns** | **0.171 ns** | **0.152 ns** |         **-** |
| **WriteEntries** | **Open**    | **NotInBook**           |  **53.34 ns** | **0.080 ns** | **0.067 ns** |         **-** |
| **WriteEntries** | **Open**    | **StartingPosition**    | **128.16 ns** | **0.300 ns** | **0.281 ns** |         **-** |
| **WriteEntries** | **Load**    | **CastleKingTakesRook** | **116.22 ns** | **0.474 ns** | **0.396 ns** |         **-** |
| **WriteEntries** | **Load**    | **NotInBook**           |  **53.54 ns** | **0.138 ns** | **0.122 ns** |         **-** |
| **WriteEntries** | **Load**    | **StartingPosition**    | **128.26 ns** | **0.332 ns** | **0.277 ns** |         **-** |
