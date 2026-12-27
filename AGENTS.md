# ChessLite Agent Guidelines

## What is ChessLite?

ChessLite is a high-performance chess library for .NET 10.0+ providing fast move generation, legal move validation, and game state management using modern chess engine data structures (bitboards, magic bitboards, Zobrist hashing).

**Core purpose**: Provide the foundational chess logic needed to build chess engines, GUIs, or games with AOT-compatible, allocation-free move generation.

## Project Structure (WHAT)

```text
src/
├── ChessLite/              # Main library (.NET 10.0, AOT-compatible)
│   ├── Movement/           # Move generation, attack tables, legality checking
│   ├── Parsing/            # FEN parser and helpers
│   ├── Primitives/         # Core types (Bitboard, Square, PieceType, etc.)
│   └── State/              # Position and Zobrist hashing
├── ChessLite.Tests/        # TUnit test suite (.NET 10.0)
├── ChessLite.Uci/          # UCI commands and messages, a second NuGet package that references ChessLite
├── ChessLite.Uci.Tests/    # TUnit test suite for ChessLite.Uci
└── ChessLite.Benchmarks/   # BenchmarkDotNet performance tests
```

`publish.yml` packs `ChessLite` and `ChessLite.Uci` at the same version. Inside `namespace ChessLite.*`, the namespace `ChessLite.Uci` hides the class `ChessLite.Parsing.Uci`, so `ChessLite.Tests` and `ChessLite.Benchmarks` must not reference `ChessLite.Uci`.

**Key architectural patterns**:

- Bitboards for piece representation (little-endian: A1=0, H8=63)
- Moves packed into 32-bit integers (see the offset constants in `src/ChessLite/Movement/Move.cs:23-29`)
- `Span<T>` and `stackalloc` for zero-allocation move generation

## How to Work on ChessLite (HOW)

### Build & Test Commands

```bash
# Build
dotnet build -c Release

# Run all tests (TUnit framework)
dotnet test -c Release

# Run everything except the slow Perft class
dotnet test -c Release --treenode-filter "/*/*/*Tests/*"

# Run specific test class
dotnet test -c Release --treenode-filter "/*/*/GenerateLegalMovesTests/*"

# Run several classes
dotnet test -c Release --treenode-filter "/*/*/(FenTests*)|(GenerateLegalMovesTests*)/*"

# Run single test method
dotnet test -c Release --treenode-filter "/*/*/*/GenerateLegalMoves_InitialPosition_Returns20Moves"

# Run test methods whose name contains a word
dotnet test -c Release --treenode-filter "/*/*/*/*Zobrist*"

# Benchmarks (pass a filter, or BenchmarkDotNet opens an interactive picker)
just bench --filter '*MakeMove*'

# Benchmark, commit and tag a release
just release vX.Y.Z
```

### Benchmarks

- The benchmark project targets .NET 11 only. It uses a BenchmarkDotNet preview because 0.15.8 can't run .NET 11. The library under test is its `net10.0` build running on the .NET 11 runtime.
- Local runs write to the gitignored `BenchmarkDotNet.Artifacts/`. Add `--job dry` to check that benchmarks run without timing them.
- `src/ChessLite.Benchmarks/Results/` holds the results of the latest release only: one `<Class>.md` per benchmark class and a `VERSION` file with the tag. Git history and tags keep older releases.
- To release, prepare the machine first: plug into AC power, close heavy apps, and run nothing else. Then run `just release vX.Y.Z`. It refuses a dirty tree or an existing tag, does a dry run of every benchmark, runs the full suite, replaces `Results/`, commits `bench: record vX.Y.Z results`, and tags that commit. Push the commit and the tag, then publish the GitHub release.
- Compare numbers only within one results set from one machine.

Tests run on Microsoft.Testing.Platform (see `global.json`), so VSTest's `--filter` does not work. Use TUnit's `--treenode-filter "/<assembly>/<namespace>/<class>/<method>"`:

- Segments match class and method names, not file names.
- A parameterized test matches by method name and runs every argument case. `/*/*/*/WriteLegalMoves_WhenSpanIsTooShort_ThrowsWithoutWritingPastEnd` runs all eight FENs.
- In an OR group, give each alternative a `*`. `(FenTests)|(GenerateLegalMovesTests)` matches nothing on TUnit 1.12.
- There is no way to exclude a class by path. The everything-except-Perft filter works only because `Perft` is the one class whose name does not end in `Tests`.
- A filter that matches tests in only one of the two test projects passes, and the other project prints `Zero tests ran`. Add `--project src/ChessLite.Tests` or `--project src/ChessLite.Uci.Tests` to run one project.
- A filter that matches nothing exits with code 8 and prints `Zero tests ran`. `--list-tests` ignores the filter, so check the `total:` line of a real run instead.

### Code Conventions

**Follow existing patterns** - the codebase is an in-context learning resource. Key conventions:

- **Performance**: Use `Span<T>`, `stackalloc`, `[MethodImpl(AggressiveInlining)]` in hot paths (see `src/ChessLite/Primitives/Bitboard.cs:38-57`)
- **Testing**: Pattern is `{MethodName}_{Scenario}_{ExpectedBehavior}` with TUnit's `await Assert.That()` (see `src/ChessLite.Tests/GenerateLegalMovesTests.cs:11-20`)
- **Allocations**: Move generation must be allocation-free. Use `stackalloc Move[Move.MaxLegalMoves]` (218, the most legal moves any position has)
**Formatting**: Enforced by `.editorconfig` (4 spaces, LF line endings, UTF-8). Let the editor handle it.
**Documentation**: XML comments required for all public APIs. See `src/ChessLite/State/Position.cs` for examples.
**Comments**: Do not write `//` or `/* */` comments; make the code clear through names and structure instead. Any comment that remains must be approved by the user. XML doc comments on public APIs are the exception.
**Commits**: Conventional Commits subject line only (e.g. `fix: deterministic zobrist keys`). Aim for 50 characters, 72 at most. No body.
**Merging**: Merge PRs with `gh pr merge --rebase`. Never squash or create a merge commit.

### Important Technical Details

- **Chess-specific constants**: 218 max legal moves (`Move.MaxLegalMoves` in `src/ChessLite/Movement/Move.cs`)
- **Bitboard operations**: See `src/ChessLite/Primitives/Bitboard.cs` for common patterns
- **Move construction**: The `Move` constructor and `Move.Create*` factories are internal. Callers outside the library get moves from a position (`TryGetLegalMove`, `TryParseUciMove`, `TryParseSanMove`, `WriteLegal*`), `Move.NullMove` or `default`. Inside the library and tests, use the factories (e.g., `Move.CreateQuiet`, `Move.CreateCapture`) in `src/ChessLite/Movement/Move.cs`

### Finding Information

When you need task-specific guidance, read these files:

- Code style details: `.editorconfig` (formatting rules)
- Project configuration: `src/ChessLite/ChessLite.csproj` (build settings, AOT, nullable)
- Test framework usage: `src/ChessLite.Tests/*.cs` (TUnit patterns)
- Performance patterns: `src/ChessLite/Primitives/Bitboard.cs`, `src/ChessLite/Movement/MoveGeneration.cs`

**Prefer file:line references over code snippets** when explaining patterns to avoid documentation drift.
