```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario          | Mean     | Error    | StdDev   | Gen0   | Allocated |
|--------- |------------------ |---------:|---------:|---------:|-------:|----------:|
| **WriteFen** | **ComplexMiddlegame** | **99.03 ns** | **0.151 ns** | **0.134 ns** | **0.0253** |     **160 B** |
| **WriteFen** | **SimpleEndgame**     | **69.77 ns** | **0.117 ns** | **0.098 ns** | **0.0165** |     **104 B** |
| **WriteFen** | **StartingPosition**  | **88.42 ns** | **0.281 ns** | **0.249 ns** | **0.0216** |     **136 B** |
