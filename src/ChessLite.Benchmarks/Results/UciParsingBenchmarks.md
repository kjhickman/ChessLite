```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 1.42 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario          | Mean      | Error     | StdDev    | Allocated |
|--------- |------------------ |----------:|----------:|----------:|----------:|
| **ParseUci** | **Capture**           |  **9.523 ns** | **0.0130 ns** | **0.0121 ns** |         **-** |
| **ParseUci** | **Chess960Castle**    | **13.737 ns** | **0.0278 ns** | **0.0246 ns** |         **-** |
| **ParseUci** | **EnPassant**         | **10.756 ns** | **0.0156 ns** | **0.0139 ns** |         **-** |
| **ParseUci** | **IllegalWellFormed** |  **6.458 ns** | **0.0137 ns** | **0.0128 ns** |         **-** |
| **ParseUci** | **Malformed**         |  **2.327 ns** | **0.0038 ns** | **0.0036 ns** |         **-** |
| **ParseUci** | **Promotion**         | **11.333 ns** | **0.0158 ns** | **0.0140 ns** |         **-** |
| **ParseUci** | **QuietMove**         | **10.458 ns** | **0.0242 ns** | **0.0226 ns** |         **-** |
| **ParseUci** | **ShortCastle**       | **18.243 ns** | **0.0453 ns** | **0.0402 ns** |         **-** |
