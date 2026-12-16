```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario          | Mean     | Error    | StdDev   | Gen0   | Allocated |
|--------- |------------------ |---------:|---------:|---------:|-------:|----------:|
| **WriteFen** | **ComplexMiddlegame** | **99.41 ns** | **2.152 ns** | **3.221 ns** | **0.0084** |     **160 B** |
| **WriteFen** | **SimpleEndgame**     | **51.32 ns** | **1.158 ns** | **1.733 ns** | **0.0055** |     **104 B** |
| **WriteFen** | **StartingPosition**  | **65.62 ns** | **1.284 ns** | **1.529 ns** | **0.0071** |     **136 B** |
