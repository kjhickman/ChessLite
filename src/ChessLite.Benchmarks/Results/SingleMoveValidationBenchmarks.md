```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method          | Scenario            | Mean      | Error     | StdDev    | Allocated |
|---------------- |-------------------- |----------:|----------:|----------:|----------:|
| **TryGetLegalMove** | **Castling**            | **12.575 ns** | **0.0456 ns** | **0.0381 ns** |         **-** |
| **TryGetLegalMove** | **EnPassant**           |  **6.829 ns** | **0.1301 ns** | **0.1278 ns** |         **-** |
| **TryGetLegalMove** | **OpenPositionCapture** |  **6.445 ns** | **0.0651 ns** | **0.0508 ns** |         **-** |
| **TryGetLegalMove** | **PawnDoublePush**      |  **6.100 ns** | **0.0683 ns** | **0.0639 ns** |         **-** |
| **TryGetLegalMove** | **PinnedRejected**      |  **6.184 ns** | **0.1003 ns** | **0.0938 ns** |         **-** |
