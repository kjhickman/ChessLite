```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method                  | MoveGenScenario    | Mean      | Error     | StdDev    | Allocated |
|------------------------ |------------------- |----------:|----------:|----------:|----------:|
| **WriteLegalMoves**         | **ComplexMiddlegame**  | **51.078 ns** | **0.1626 ns** | **0.1358 ns** |         **-** |
| WriteLegalTacticalMoves | ComplexMiddlegame  | 24.429 ns | 0.1264 ns | 0.1182 ns |         - |
| WriteLegalQuietMoves    | ComplexMiddlegame  | 49.024 ns | 0.1644 ns | 0.1372 ns |         - |
| HasAnyLegalMove         | ComplexMiddlegame  |  8.509 ns | 0.0234 ns | 0.0219 ns |         - |
| **WriteLegalMoves**         | **DoubleCheck**        | **16.022 ns** | **0.0455 ns** | **0.0404 ns** |         **-** |
| WriteLegalTacticalMoves | DoubleCheck        |  8.417 ns | 0.0296 ns | 0.0277 ns |         - |
| WriteLegalQuietMoves    | DoubleCheck        | 16.332 ns | 0.2157 ns | 0.1801 ns |         - |
| HasAnyLegalMove         | DoubleCheck        | 13.421 ns | 0.0415 ns | 0.0367 ns |         - |
| **WriteLegalMoves**         | **OpenPosition**       | **65.078 ns** | **0.2766 ns** | **0.2587 ns** |         **-** |
| WriteLegalTacticalMoves | OpenPosition       | 29.198 ns | 0.1420 ns | 0.1259 ns |         - |
| WriteLegalQuietMoves    | OpenPosition       | 57.703 ns | 0.2444 ns | 0.2041 ns |         - |
| HasAnyLegalMove         | OpenPosition       |  9.435 ns | 0.1181 ns | 0.1047 ns |         - |
| **WriteLegalMoves**         | **SingleCheckEvasion** | **36.384 ns** | **0.5145 ns** | **0.4812 ns** |         **-** |
| WriteLegalTacticalMoves | SingleCheckEvasion | 23.220 ns | 0.1352 ns | 0.1198 ns |         - |
| WriteLegalQuietMoves    | SingleCheckEvasion | 36.392 ns | 0.2287 ns | 0.1786 ns |         - |
| HasAnyLegalMove         | SingleCheckEvasion | 15.358 ns | 0.0847 ns | 0.0661 ns |         - |
| **WriteLegalMoves**         | **StartingPosition**   | **34.589 ns** | **0.1107 ns** | **0.0981 ns** |         **-** |
| WriteLegalTacticalMoves | StartingPosition   | 22.569 ns | 0.1371 ns | 0.1215 ns |         - |
| WriteLegalQuietMoves    | StartingPosition   | 34.765 ns | 0.2129 ns | 0.1887 ns |         - |
| HasAnyLegalMove         | StartingPosition   |  8.705 ns | 0.0887 ns | 0.0786 ns |         - |
