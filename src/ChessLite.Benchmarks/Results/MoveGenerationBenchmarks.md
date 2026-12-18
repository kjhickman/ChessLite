```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method                  | MoveGenScenario    | Mean      | Error     | StdDev    | Allocated |
|------------------------ |------------------- |----------:|----------:|----------:|----------:|
| **WriteLegalMoves**         | **ComplexMiddlegame**  | **43.717 ns** | **0.6694 ns** | **0.6261 ns** |         **-** |
| WriteLegalTacticalMoves | ComplexMiddlegame  | 20.488 ns | 0.2478 ns | 0.2318 ns |         - |
| WriteLegalQuietMoves    | ComplexMiddlegame  | 42.675 ns | 0.7006 ns | 0.6554 ns |         - |
| HasAnyLegalMove         | ComplexMiddlegame  |  7.118 ns | 0.0985 ns | 0.0922 ns |         - |
| **WriteLegalMoves**         | **DoubleCheck**        | **12.377 ns** | **0.2432 ns** | **0.2603 ns** |         **-** |
| WriteLegalTacticalMoves | DoubleCheck        |  6.794 ns | 0.1047 ns | 0.0979 ns |         - |
| WriteLegalQuietMoves    | DoubleCheck        | 12.460 ns | 0.2013 ns | 0.1883 ns |         - |
| HasAnyLegalMove         | DoubleCheck        | 10.045 ns | 0.1415 ns | 0.1254 ns |         - |
| **WriteLegalMoves**         | **OpenPosition**       | **52.884 ns** | **0.7410 ns** | **0.6932 ns** |         **-** |
| WriteLegalTacticalMoves | OpenPosition       | 25.207 ns | 0.3320 ns | 0.2943 ns |         - |
| WriteLegalQuietMoves    | OpenPosition       | 46.830 ns | 0.6816 ns | 0.6376 ns |         - |
| HasAnyLegalMove         | OpenPosition       |  7.316 ns | 0.1057 ns | 0.0989 ns |         - |
| **WriteLegalMoves**         | **SingleCheckEvasion** | **29.977 ns** | **0.4541 ns** | **0.4247 ns** |         **-** |
| WriteLegalTacticalMoves | SingleCheckEvasion | 18.635 ns | 0.1827 ns | 0.1709 ns |         - |
| WriteLegalQuietMoves    | SingleCheckEvasion | 29.591 ns | 0.2380 ns | 0.2226 ns |         - |
| HasAnyLegalMove         | SingleCheckEvasion | 11.356 ns | 0.1951 ns | 0.1825 ns |         - |
| **WriteLegalMoves**         | **StartingPosition**   | **29.605 ns** | **0.3906 ns** | **0.3654 ns** |         **-** |
| WriteLegalTacticalMoves | StartingPosition   | 17.251 ns | 0.1209 ns | 0.1010 ns |         - |
| WriteLegalQuietMoves    | StartingPosition   | 29.353 ns | 0.3270 ns | 0.3058 ns |         - |
| HasAnyLegalMove         | StartingPosition   |  6.678 ns | 0.0978 ns | 0.0914 ns |         - |
