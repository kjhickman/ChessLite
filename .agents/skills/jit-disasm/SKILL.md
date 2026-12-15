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

- The runtime prints its own listings with `DOTNET_JitDisasm`. Each listing header names the tier, PGO data, and inlinee counts. Run the benchmark in-process so one process writes the file, and filter to one benchmark case:

  ```bash
  dotnet build -c Release src/ChessLite.Benchmarks
  DOTNET_JitDisasm='Generate' DOTNET_JitStdOutFile=/path/outside/repo/jit.txt \
    dotnet src/ChessLite.Benchmarks/bin/Release/net11.0/ChessLite.Benchmarks.dll \
    --filter '*PerftBenchmarks*StartingPosition*' --job short --inProcess
  ```

  An in-process run shares one JIT profile across every case it runs, so a method's `Tier1` code follows whichever case warmed it first.

  The file holds one listing per tier. Read the listing whose header says `Tier1`. `DOTNET_JitDisasmSummary=1` lists every method the JIT compiled, with its tier and code size. The filter matches the JIT's method names, such as `<Main>$` for top-level statements, so use `*` wildcards when a name doesn't match.

## Pitfalls

- `--job dry` captures Tier-0 code, which is unoptimized. Use `--job short` or a longer job.
- Generated code differs between arm64 and x64. Run `uname -m` to see which one you are reading. CI runs on x64.
- To compare two versions, save each listing outside the repo and diff the `Tier1` listings. Addresses loaded as constants change on every run (`movz`/`movk` on arm64, 64-bit `mov` immediates on x64), so ignore those lines. Then confirm the change with a BenchmarkDotNet run.
