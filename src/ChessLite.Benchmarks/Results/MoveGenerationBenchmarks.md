```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method                  | MoveGenScenario    | Mean      | Error     | StdDev    | Allocated |
|------------------------ |------------------- |----------:|----------:|----------:|----------:|
| **WriteLegalMoves**         | **ComplexMiddlegame**  | **50.960 ns** | **0.0358 ns** | **0.0299 ns** |         **-** |
| WriteLegalTacticalMoves | ComplexMiddlegame  | 24.375 ns | 0.0190 ns | 0.0149 ns |         - |
| WriteLegalQuietMoves    | ComplexMiddlegame  | 48.719 ns | 0.1066 ns | 0.0997 ns |         - |
| HasAnyLegalMove         | ComplexMiddlegame  |  8.455 ns | 0.0107 ns | 0.0101 ns |         - |
| **WriteLegalMoves**         | **DoubleCheck**        | **15.931 ns** | **0.0207 ns** | **0.0193 ns** |         **-** |
| WriteLegalTacticalMoves | DoubleCheck        |  8.348 ns | 0.0190 ns | 0.0159 ns |         - |
| WriteLegalQuietMoves    | DoubleCheck        | 15.934 ns | 0.0331 ns | 0.0309 ns |         - |
| HasAnyLegalMove         | DoubleCheck        | 13.287 ns | 0.0160 ns | 0.0142 ns |         - |
| **WriteLegalMoves**         | **OpenPosition**       | **64.438 ns** | **0.1702 ns** | **0.1509 ns** |         **-** |
| WriteLegalTacticalMoves | OpenPosition       | 28.748 ns | 0.0511 ns | 0.0426 ns |         - |
| WriteLegalQuietMoves    | OpenPosition       | 56.830 ns | 0.1152 ns | 0.1077 ns |         - |
| HasAnyLegalMove         | OpenPosition       |  9.080 ns | 0.0149 ns | 0.0125 ns |         - |
| **WriteLegalMoves**         | **SingleCheckEvasion** | **35.641 ns** | **0.0558 ns** | **0.0466 ns** |         **-** |
| WriteLegalTacticalMoves | SingleCheckEvasion | 22.794 ns | 0.0269 ns | 0.0225 ns |         - |
| WriteLegalQuietMoves    | SingleCheckEvasion | 35.598 ns | 0.0698 ns | 0.0619 ns |         - |
| HasAnyLegalMove         | SingleCheckEvasion | 15.106 ns | 0.0195 ns | 0.0172 ns |         - |
| **WriteLegalMoves**         | **StartingPosition**   | **33.940 ns** | **0.0813 ns** | **0.0720 ns** |         **-** |
| WriteLegalTacticalMoves | StartingPosition   | 22.172 ns | 0.0463 ns | 0.0433 ns |         - |
| WriteLegalQuietMoves    | StartingPosition   | 33.964 ns | 0.0315 ns | 0.0263 ns |         - |
| HasAnyLegalMove         | StartingPosition   |  8.468 ns | 0.0106 ns | 0.0088 ns |         - |
