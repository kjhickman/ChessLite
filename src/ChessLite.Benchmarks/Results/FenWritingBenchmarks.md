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
| **WriteFen** | **ComplexMiddlegame** | **103.37 ns** | **1.902 ns** | **1.779 ns** | **0.0085** |     **160 B** |
| **WriteFen** | **SimpleEndgame**     |  **62.97 ns** | **0.878 ns** | **0.821 ns** | **0.0055** |     **104 B** |
| **WriteFen** | **StartingPosition**  |  **75.34 ns** | **0.896 ns** | **0.794 ns** | **0.0071** |     **136 B** |
