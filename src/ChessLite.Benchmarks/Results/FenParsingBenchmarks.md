```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario          | Mean      | Error    | StdDev   | Gen0   | Allocated |
|--------- |------------------ |----------:|---------:|---------:|-------:|----------:|
| **ParseFen** | **ComplexMiddlegame** | **257.12 ns** | **0.738 ns** | **0.654 ns** | **0.0751** |     **472 B** |
| **ParseFen** | **MalformedRank**     |  **91.61 ns** | **0.853 ns** | **0.757 ns** |      **-** |         **-** |
| **ParseFen** | **MissingKing**       | **140.66 ns** | **1.336 ns** | **1.250 ns** |      **-** |         **-** |
| **ParseFen** | **SimpleEndgame**     | **156.47 ns** | **0.250 ns** | **0.234 ns** | **0.0750** |     **472 B** |
| **ParseFen** | **StartingPosition**  | **243.73 ns** | **1.977 ns** | **1.849 ns** | **0.0744** |     **472 B** |
| **ParseFen** | **WithEnPassant**     | **268.52 ns** | **0.968 ns** | **0.906 ns** | **0.0747** |     **472 B** |
