```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario          | Mean      | Error    | StdDev   | Gen0   | Allocated |
|--------- |------------------ |----------:|---------:|---------:|-------:|----------:|
| **ParseFen** | **ComplexMiddlegame** | **207.11 ns** | **6.491 ns** | **9.514 ns** | **0.0250** |     **472 B** |
| **ParseFen** | **MalformedRank**     |  **66.43 ns** | **2.087 ns** | **3.124 ns** |      **-** |         **-** |
| **ParseFen** | **MissingKing**       |  **93.64 ns** | **1.205 ns** | **1.127 ns** |      **-** |         **-** |
| **ParseFen** | **SimpleEndgame**     | **108.89 ns** | **1.652 ns** | **1.465 ns** | **0.0247** |     **472 B** |
| **ParseFen** | **StartingPosition**  | **164.11 ns** | **2.902 ns** | **2.423 ns** | **0.0246** |     **472 B** |
| **ParseFen** | **WithEnPassant**     | **190.86 ns** | **3.862 ns** | **5.781 ns** | **0.0246** |     **472 B** |
