```

BenchmarkDotNet v0.16.0-preview.2, macOS Tahoe 26.7.3 (25G342) [Darwin 25.6.0]
Apple M1 Pro, 1 CPU, 8 logical and 8 physical cores
Memory: 16 GB Total, 0.4 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a
  Job-DLCUZX : .NET 11.0.0 (11.0.0, 11.0.26.53018), Arm64 RyuJIT armv8.0-a

IterationTime=250ms  MaxIterationCount=30  

```
| Method   | Scenario          | Mean      | Error     | StdDev    | Allocated |
|--------- |------------------ |----------:|----------:|----------:|----------:|
| **ParseUci** | **Capture**           |  **9.538 ns** | **0.0226 ns** | **0.0212 ns** |         **-** |
| **ParseUci** | **Chess960Castle**    | **13.764 ns** | **0.0337 ns** | **0.0282 ns** |         **-** |
| **ParseUci** | **EnPassant**         | **10.776 ns** | **0.0304 ns** | **0.0270 ns** |         **-** |
| **ParseUci** | **IllegalWellFormed** |  **6.512 ns** | **0.0139 ns** | **0.0130 ns** |         **-** |
| **ParseUci** | **Malformed**         |  **2.351 ns** | **0.0090 ns** | **0.0085 ns** |         **-** |
| **ParseUci** | **Promotion**         | **11.593 ns** | **0.2267 ns** | **0.2010 ns** |         **-** |
| **ParseUci** | **QuietMove**         | **10.638 ns** | **0.1556 ns** | **0.1853 ns** |         **-** |
| **ParseUci** | **ShortCastle**       | **18.333 ns** | **0.2556 ns** | **0.2391 ns** |         **-** |
