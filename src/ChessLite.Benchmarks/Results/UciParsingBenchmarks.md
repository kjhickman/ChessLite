```

BenchmarkDotNet v0.16.0-preview.2, Linux NixOS 27.05 (Axolotl)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 16 physical cores
Memory: 62.65 GB Total, 55.94 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario          | Mean      | Error     | StdDev    | Allocated |
|--------- |------------------ |----------:|----------:|----------:|----------:|
| **ParseUci** | **Capture**           |  **7.069 ns** | **0.0585 ns** | **0.0519 ns** |         **-** |
| **ParseUci** | **Chess960Castle**    | **10.229 ns** | **0.0979 ns** | **0.0868 ns** |         **-** |
| **ParseUci** | **EnPassant**         |  **8.264 ns** | **0.0841 ns** | **0.0746 ns** |         **-** |
| **ParseUci** | **IllegalWellFormed** |  **4.904 ns** | **0.0446 ns** | **0.0417 ns** |         **-** |
| **ParseUci** | **Malformed**         |  **2.084 ns** | **0.0132 ns** | **0.0117 ns** |         **-** |
| **ParseUci** | **Promotion**         |  **9.519 ns** | **0.1015 ns** | **0.0950 ns** |         **-** |
| **ParseUci** | **QuietMove**         |  **7.892 ns** | **0.0879 ns** | **0.0822 ns** |         **-** |
| **ParseUci** | **ShortCastle**       | **13.046 ns** | **0.0782 ns** | **0.0731 ns** |         **-** |
