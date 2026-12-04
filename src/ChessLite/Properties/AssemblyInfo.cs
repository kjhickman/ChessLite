using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("ChessLite.Tests")]
[assembly: InternalsVisibleTo("ChessLite.Benchmarks")]

// Move buffers are written before they are read, so skip zero-initializing stackalloc memory.
[module: SkipLocalsInit]
