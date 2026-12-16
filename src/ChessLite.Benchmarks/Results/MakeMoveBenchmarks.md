```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method                            | Scenario  | Mean     | Error    | StdDev   | Allocated |
|---------------------------------- |---------- |---------:|---------:|---------:|----------:|
| **MakeMoveUncheckedAndUndo**          | **Capture**   | **13.28 ns** | **0.158 ns** | **0.132 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Capture   | 19.30 ns | 0.325 ns | 0.304 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Castle**    | **13.22 ns** | **0.184 ns** | **0.163 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Castle    | 20.19 ns | 0.238 ns | 0.199 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **EnPassant** | **13.72 ns** | **0.124 ns** | **0.116 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | EnPassant | 19.75 ns | 0.231 ns | 0.193 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Promotion** | **11.76 ns** | **0.111 ns** | **0.093 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Promotion | 18.06 ns | 0.997 ns | 1.492 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Quiet**     | **11.11 ns** | **0.399 ns** | **0.597 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Quiet     | 15.74 ns | 0.181 ns | 0.194 ns |         - |
