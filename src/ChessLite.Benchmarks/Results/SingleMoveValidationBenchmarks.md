```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method          | Scenario            | Mean      | Error     | StdDev    | Allocated |
|---------------- |-------------------- |----------:|----------:|----------:|----------:|
| **TryGetLegalMove** | **Castling**            | **12.211 ns** | **0.0816 ns** | **0.0763 ns** |         **-** |
| **TryGetLegalMove** | **EnPassant**           |  **6.283 ns** | **0.0980 ns** | **0.0869 ns** |         **-** |
| **TryGetLegalMove** | **OpenPositionCapture** |  **5.852 ns** | **0.0382 ns** | **0.0319 ns** |         **-** |
| **TryGetLegalMove** | **PawnDoublePush**      |  **5.989 ns** | **0.1193 ns** | **0.1277 ns** |         **-** |
| **TryGetLegalMove** | **PinnedRejected**      |  **5.697 ns** | **0.0391 ns** | **0.0347 ns** |         **-** |
