```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method                            | Scenario             | Mean     | Error    | StdDev   | Allocated |
|---------------------------------- |--------------------- |---------:|---------:|---------:|----------:|
| **MakeMoveUncheckedAndUndo**          | **Capture**              | **12.75 ns** | **0.082 ns** | **0.073 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Capture              | 19.96 ns | 0.399 ns | 0.427 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Castle**               | **14.11 ns** | **0.210 ns** | **0.186 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Castle               | 21.03 ns | 0.396 ns | 0.370 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Doubl(...)idate [24]** | **16.04 ns** | **0.132 ns** | **0.117 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Doubl(...)idate [24] | 21.26 ns | 0.268 ns | 0.238 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Doubl(...)ePawn [25]** | **12.36 ns** | **0.128 ns** | **0.114 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Doubl(...)ePawn [25] | 17.47 ns | 0.348 ns | 0.440 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Doubl(...)idate [25]** | **15.57 ns** | **0.107 ns** | **0.095 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Doubl(...)idate [25] | 20.80 ns | 0.167 ns | 0.148 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **EnPassant**            | **13.90 ns** | **0.139 ns** | **0.130 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | EnPassant            | 20.70 ns | 0.187 ns | 0.175 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Promotion**            | **11.80 ns** | **0.112 ns** | **0.105 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Promotion            | 17.32 ns | 0.172 ns | 0.161 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Quiet**                | **10.57 ns** | **0.207 ns** | **0.193 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Quiet                | 16.88 ns | 0.201 ns | 0.188 ns |         - |
