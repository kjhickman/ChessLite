```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario          | Mean      | Error    | StdDev   | Gen0   | Allocated |
|--------- |------------------ |----------:|---------:|---------:|-------:|----------:|
| **ParseFen** | **ComplexMiddlegame** | **234.11 ns** | **5.499 ns** | **8.231 ns** | **0.0246** |     **472 B** |
| **ParseFen** | **MalformedRank**     |  **68.21 ns** | **0.638 ns** | **0.565 ns** |      **-** |         **-** |
| **ParseFen** | **MissingKing**       | **106.57 ns** | **1.278 ns** | **1.133 ns** |      **-** |         **-** |
| **ParseFen** | **SimpleEndgame**     | **149.45 ns** | **2.088 ns** | **1.953 ns** | **0.0250** |     **472 B** |
| **ParseFen** | **StartingPosition**  | **213.45 ns** | **3.659 ns** | **3.423 ns** | **0.0244** |     **472 B** |
| **ParseFen** | **WithEnPassant**     | **221.48 ns** | **3.529 ns** | **3.301 ns** | **0.0243** |     **472 B** |
