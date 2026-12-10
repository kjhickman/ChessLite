---
name: jit-disasm
description: Use when reading the machine code the .NET JIT generates for ChessLite hot paths, to find bounds checks, missed inlining, extra copies, or poor use of intrinsics, or to compare generated code before and after a change.
---

# JIT disassembly

Read the generated code for the methods a profile shows as hot, and use your own knowledge of RyuJIT to judge it. The `profiling` skill finds those methods.

## Tools

- BenchmarkDotNet's disassembler writes the benchmark method and its callees to `BenchmarkDotNet.Artifacts/results/*-asm.md`. Use `--disasmDepth` to follow calls deeper:

  ```bash
  dotnet run -c Release --project src/ChessLite.Benchmarks -- --filter '*PerftBenchmarks*' --job short --disasm --disasmDepth 3
  ```

- The runtime prints its own listings with `DOTNET_JitDisasm`. Each listing header names the tier, PGO data, and inlinee counts. Run the benchmark in-process so one process writes the file:

  ```bash
  dotnet build -c Release src/ChessLite.Benchmarks
  DOTNET_JitDisasm='Generate' DOTNET_JitStdOutFile=/path/outside/repo/jit.txt \
    dotnet src/ChessLite.Benchmarks/bin/Release/net10.0/ChessLite.Benchmarks.dll \
    --filter '*PerftBenchmarks*' --job short --inProcess
  ```

  The file holds one listing per tier. Read the listing whose header says `Tier1`. `DOTNET_JitDisasmSummary=1` lists every method the JIT compiled, with its tier and code size. The filter matches the JIT's method names, such as `<Main>$` for top-level statements, so use `*` wildcards when a name doesn't match.

## Pitfalls

- `--job dry` captures Tier-0 code, which is unoptimized. Use `--job short` or a longer job.
- This machine is arm64. CI runs on x64, so the generated code differs there.
- To compare two versions, save each listing outside the repo and diff the `Tier1` listings. Addresses in `movz`/`movk` constants change on every run, so ignore those lines. Then confirm the change with a BenchmarkDotNet run.
