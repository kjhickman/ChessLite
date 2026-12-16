```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method                  | MoveGenScenario    | Mean      | Error     | StdDev    | Allocated |
|------------------------ |------------------- |----------:|----------:|----------:|----------:|
| **WriteLegalMoves**         | **ComplexMiddlegame**  | **42.271 ns** | **0.3393 ns** | **0.3174 ns** |         **-** |
| WriteLegalTacticalMoves | ComplexMiddlegame  | 19.829 ns | 0.3263 ns | 0.3052 ns |         - |
| WriteLegalQuietMoves    | ComplexMiddlegame  | 40.450 ns | 0.5079 ns | 0.4751 ns |         - |
| HasAnyLegalMove         | ComplexMiddlegame  |  6.516 ns | 0.0924 ns | 0.0772 ns |         - |
| **WriteLegalMoves**         | **DoubleCheck**        | **12.159 ns** | **0.1929 ns** | **0.1611 ns** |         **-** |
| WriteLegalTacticalMoves | DoubleCheck        |  6.705 ns | 0.0417 ns | 0.0348 ns |         - |
| WriteLegalQuietMoves    | DoubleCheck        | 13.765 ns | 0.4503 ns | 0.6740 ns |         - |
| HasAnyLegalMove         | DoubleCheck        | 11.056 ns | 0.3587 ns | 0.5368 ns |         - |
| **WriteLegalMoves**         | **OpenPosition**       | **57.189 ns** | **1.6883 ns** | **2.5270 ns** |         **-** |
| WriteLegalTacticalMoves | OpenPosition       | 26.685 ns | 0.8651 ns | 1.2948 ns |         - |
| WriteLegalQuietMoves    | OpenPosition       | 48.712 ns | 2.6467 ns | 3.9614 ns |         - |
| HasAnyLegalMove         | OpenPosition       |  7.098 ns | 0.1191 ns | 0.1056 ns |         - |
| **WriteLegalMoves**         | **SingleCheckEvasion** | **28.141 ns** | **0.4606 ns** | **0.4083 ns** |         **-** |
| WriteLegalTacticalMoves | SingleCheckEvasion | 17.960 ns | 0.2193 ns | 0.1831 ns |         - |
| WriteLegalQuietMoves    | SingleCheckEvasion | 28.123 ns | 0.2926 ns | 0.2737 ns |         - |
| HasAnyLegalMove         | SingleCheckEvasion | 11.046 ns | 0.1920 ns | 0.1702 ns |         - |
| **WriteLegalMoves**         | **StartingPosition**   | **28.877 ns** | **0.4354 ns** | **0.4073 ns** |         **-** |
| WriteLegalTacticalMoves | StartingPosition   | 17.324 ns | 0.1620 ns | 0.1436 ns |         - |
| WriteLegalQuietMoves    | StartingPosition   | 28.852 ns | 0.2834 ns | 0.2513 ns |         - |
| HasAnyLegalMove         | StartingPosition   |  7.386 ns | 0.2634 ns | 0.3942 ns |         - |
