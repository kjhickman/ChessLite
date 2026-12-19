```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method                            | Scenario             | Mean     | Error    | StdDev   | Allocated |
|---------------------------------- |--------------------- |---------:|---------:|---------:|----------:|
| **MakeMoveUncheckedAndUndo**          | **Capture**              | **16.26 ns** | **0.131 ns** | **0.116 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Capture              | 24.53 ns | 0.115 ns | 0.096 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Castle**               | **16.91 ns** | **0.033 ns** | **0.031 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Castle               | 26.60 ns | 0.219 ns | 0.171 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Doubl(...)idate [24]** | **19.06 ns** | **0.050 ns** | **0.047 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Doubl(...)idate [24] | 26.26 ns | 0.340 ns | 0.284 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Doubl(...)ePawn [25]** | **15.50 ns** | **0.062 ns** | **0.052 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Doubl(...)ePawn [25] | 21.77 ns | 0.066 ns | 0.062 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Doubl(...)idate [25]** | **19.00 ns** | **0.070 ns** | **0.066 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Doubl(...)idate [25] | 26.33 ns | 0.218 ns | 0.193 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **EnPassant**            | **17.74 ns** | **0.084 ns** | **0.070 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | EnPassant            | 26.11 ns | 0.077 ns | 0.068 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Promotion**            | **14.87 ns** | **0.051 ns** | **0.047 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Promotion            | 21.21 ns | 0.079 ns | 0.070 ns |         - |
| **MakeMoveUncheckedAndUndo**          | **Quiet**                | **14.12 ns** | **0.034 ns** | **0.030 ns** |         **-** |
| MakeMoveUncheckedAndUndoWithDelta | Quiet                | 19.99 ns | 0.155 ns | 0.129 ns |         - |
