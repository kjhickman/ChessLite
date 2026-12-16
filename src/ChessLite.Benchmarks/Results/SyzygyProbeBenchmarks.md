```

BenchmarkDotNet v0.16.0-preview.2, Windows 11 (10.0.26300.9974)
Intel Core i9-14900KF 3.19GHz, 1 CPU, 32 logical and 24 physical cores
Memory: 127.7 GB Total, 104.79 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-RNHBWE : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Affinity=00000000000000001111111111111111  IterationTime=250ms  MaxIterationCount=30  

```
| Method               | Mean          | Error      | StdDev     | Allocated |
|--------------------- |--------------:|-----------:|-----------:|----------:|
| TryProbeWdl          |   115.5799 ns |  0.9410 ns |  0.8342 ns |         - |
| TryProbeDtz          | 1,954.0326 ns | 36.5142 ns | 34.1554 ns |         - |
| TryProbeWdlUncovered |     0.6232 ns |  0.0039 ns |  0.0037 ns |         - |
