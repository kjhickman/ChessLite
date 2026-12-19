```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method          | Scenario            | Mean      | Error     | StdDev    | Allocated |
|---------------- |-------------------- |----------:|----------:|----------:|----------:|
| **TryGetLegalMove** | **Castling**            | **17.429 ns** | **0.1027 ns** | **0.0960 ns** |         **-** |
| **TryGetLegalMove** | **EnPassant**           |  **8.105 ns** | **0.0192 ns** | **0.0180 ns** |         **-** |
| **TryGetLegalMove** | **OpenPositionCapture** |  **8.241 ns** | **0.0727 ns** | **0.0645 ns** |         **-** |
| **TryGetLegalMove** | **PawnDoublePush**      |  **7.535 ns** | **0.0550 ns** | **0.0514 ns** |         **-** |
| **TryGetLegalMove** | **PinnedRejected**      |  **8.154 ns** | **0.0581 ns** | **0.0543 ns** |         **-** |
