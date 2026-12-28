```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method                            | Scenario             | Mean     | Error    | StdDev   | Allocated |
|---------------------------------- |--------------------- |---------:|---------:|---------:|----------:|
| **MakeMoveUncheckedAndUndo**          | **Capture**              | **16.09 ns** | **0.023 ns** | **0.022 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Capture              | 24.30 ns | 0.072 ns | 0.067 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Castle**               | **16.88 ns** | **0.027 ns** | **0.024 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Castle               | 26.45 ns | 0.090 ns | 0.080 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Doubl(...)idate [24]** | **18.85 ns** | **0.018 ns** | **0.015 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Doubl(...)idate [24] | 25.54 ns | 0.054 ns | 0.048 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Doubl(...)ePawn [25]** | **15.65 ns** | **0.024 ns** | **0.023 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Doubl(...)ePawn [25] | 21.54 ns | 0.041 ns | 0.038 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Doubl(...)idate [25]** | **18.67 ns** | **0.023 ns** | **0.020 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Doubl(...)idate [25] | 25.60 ns | 0.039 ns | 0.036 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **EnPassant**            | **17.55 ns** | **0.047 ns** | **0.041 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | EnPassant            | 25.88 ns | 0.025 ns | 0.022 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Promotion**            | **15.24 ns** | **0.026 ns** | **0.024 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Promotion            | 20.91 ns | 0.047 ns | 0.042 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Quiet**                | **13.84 ns** | **0.018 ns** | **0.015 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Quiet                | 19.72 ns | 0.048 ns | 0.040 ns |         - |
