```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method          | Scenario            | Mean      | Error     | StdDev    | Allocated |
|---------------- |-------------------- |----------:|----------:|----------:|----------:|
| **TryGetLegalMove** | **Castling**            | **17.341 ns** | **0.0381 ns** | **0.0357 ns** |         **-** |
| **TryGetLegalMove** | **EnPassant**           |  **8.128 ns** | **0.0164 ns** | **0.0146 ns** |         **-** |
| **TryGetLegalMove** | **OpenPositionCapture** |  **8.220 ns** | **0.0175 ns** | **0.0163 ns** |         **-** |
| **TryGetLegalMove** | **PawnDoublePush**      |  **7.506 ns** | **0.0173 ns** | **0.0162 ns** |         **-** |
| **TryGetLegalMove** | **PinnedRejected**      |  **8.121 ns** | **0.0118 ns** | **0.0111 ns** |         **-** |
