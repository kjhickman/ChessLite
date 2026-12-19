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
| **WriteFen** | **ComplexMiddlegame** | **101.18 ns** | **1.714 ns** | **1.604 ns** | **0.0255** |     **160 B** |
| **WriteFen** | **SimpleEndgame**     |  **70.43 ns** | **0.601 ns** | **0.533 ns** | **0.0163** |     **104 B** |
| **WriteFen** | **StartingPosition**  |  **90.13 ns** | **0.283 ns** | **0.251 ns** | **0.0214** |     **136 B** |
