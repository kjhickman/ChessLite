---
name: profiling
description: Use when finding where ChessLite spends CPU time: collecting traces of benchmarks with dotnet-trace or the BenchmarkDotNet EventPipe profiler, analyzing .nettrace files with pvanalyze, or sampling native code with samply or Instruments.
---

# Profiling

Pick the tool that answers the question, and use your own knowledge of it. This file lists what is installed and what behaves differently in this repo.

## Tools

- `just dotnet-trace <args>` and `just pvanalyze <args>` run each tool through `dotnet dnx` at the version the `justfile` pins.
- BenchmarkDotNet's EventPipe profiler is the default way to trace one benchmark. It writes a `.nettrace` and a `.speedscope.json` file for each benchmark case to `BenchmarkDotNet.Artifacts/` at the repo root:

  ```bash
  dotnet run -c Release --project src/ChessLite.Benchmarks -- --filter '*PerftBenchmarks*' --job short --profiler EP
  ```

- `pvanalyze` reads `.nettrace` files. Use `calltree --caller-callee <method>` and `--format json` for answers you can act on. Run `pvanalyze --help` for the other commands.
- `dotnet-trace report <trace> topN` gives a quick hot-method list.
- For CPU samples from `dotnet-trace collect`, pass `--profile dotnet-sampled-thread-time`. The `cpu-sampling` profile belongs to `collect-linux`.
- samply and Xcode Instruments (`xctrace`) sample native code, so they can show the hot instructions inside a method. Neither has been tested on ChessLite yet. samply needs `DOTNET_PerfMapEnabled=1` to name JIT-compiled methods. Instruments needs a NativeAOT build to show method names. NativeAOT code is compiled without dynamic PGO, so confirm any speedup with BenchmarkDotNet before you trust it.

## Pitfalls

- BenchmarkDotNet runs each benchmark in a child process. `dotnet-trace collect -- dotnet run ...` traces the parent and misses the benchmark. Use `--profiler EP`, or add `--inProcess` when another tool must launch the process.
- On macOS, EventPipe also samples blocked threads. Most samples in a benchmark trace are thread-pool waits, and many samples on the benchmark thread have no stack. `pvanalyze cpustacks` shows those samples as `Thread (<id>)` rows. Rank ChessLite methods against each other, and don't read a method's percentage of the whole trace as its share of the work.
- A profile measures where time goes, not whether a change helped. Confirm every change with a normal BenchmarkDotNet run, and compare against a baseline run on the same machine.
- Don't measure with `--inProcess`. It runs every selected case in one process, so the cases that run first shape the JIT code that later cases get. A normal run gives each case its own process.
- Read the generated code with the `jit-disasm` skill when a hot method has no obvious algorithmic cost.
