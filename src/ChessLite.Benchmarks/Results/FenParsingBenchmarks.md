```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario          | Mean      | Error    | StdDev   | Gen0   | Allocated |
|--------- |------------------ |----------:|---------:|---------:|-------:|----------:|
| **ParseFen** | **ComplexMiddlegame** | **262.04 ns** | **2.547 ns** | **2.127 ns** | **0.0749** |     **472 B** |
| **ParseFen** | **MalformedRank**     |  **92.54 ns** | **0.708 ns** | **0.662 ns** |      **-** |         **-** |
| **ParseFen** | **MissingKing**       | **144.50 ns** | **1.611 ns** | **1.345 ns** |      **-** |         **-** |
| **ParseFen** | **SimpleEndgame**     | **160.82 ns** | **1.897 ns** | **1.775 ns** | **0.0747** |     **472 B** |
| **ParseFen** | **StartingPosition**  | **245.66 ns** | **1.717 ns** | **1.434 ns** | **0.0751** |     **472 B** |
| **ParseFen** | **WithEnPassant**     | **277.58 ns** | **5.500 ns** | **6.755 ns** | **0.0743** |     **472 B** |
