using BenchmarkDotNet.Attributes;
using ChessLite.Syzygy;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class SyzygyLoadBenchmarks
{
    private const int CompleteFileLength = 16;

    private static readonly string[] Suffixes = [".rtbw", ".rtbz"];

    private string _root = null!;
    private string _syzygyPath = null!;

    public enum TableLayout
    {
        FivePiecesInOneDirectory,
        SevenPiecesInOneDirectory,
        SevenPiecesInFiveDirectories,
    }

    [Params(TableLayout.FivePiecesInOneDirectory, TableLayout.SevenPiecesInOneDirectory, TableLayout.SevenPiecesInFiveDirectories)]
    public TableLayout Layout { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _root = Directory.CreateTempSubdirectory("chesslite-bench-").FullName;
        var maxPieces = Layout == TableLayout.FivePiecesInOneDirectory ? 5 : 7;
        var directories = new SortedSet<string>(StringComparer.Ordinal);
        var fileCount = 0;
        foreach (var material in SyzygyMaterial.AllTables().Where(material => material.PieceCount <= maxPieces))
        {
            foreach (var suffix in Suffixes)
            {
                var directory = Path.Combine(_root, DirectoryOf(material.PieceCount, suffix));
                if (directories.Add(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllBytes(Path.Combine(directory, material.Name + suffix), new byte[CompleteFileLength]);
                fileCount++;
            }
        }

        _syzygyPath = string.Join(Path.PathSeparator, directories);
        using var tables = SyzygyTablebases.Load(_syzygyPath);
        if (tables.MaxPieces != maxPieces || 2 * tables.WdlTableCount != fileCount || 2 * tables.DtzTableCount != fileCount)
        {
            throw new InvalidOperationException($"Load found {tables.WdlTableCount} WDL and {tables.DtzTableCount} DTZ tables among {fileCount} files.");
        }
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        Directory.Delete(_root, recursive: true);
    }

    [Benchmark]
    public int Load()
    {
        using var tables = SyzygyTablebases.Load(_syzygyPath);
        return tables.WdlTableCount;
    }

    private string DirectoryOf(int pieceCount, string suffix)
    {
        if (Layout != TableLayout.SevenPiecesInFiveDirectories)
        {
            return "all";
        }

        return pieceCount <= 5 ? "3-4-5" : $"{pieceCount}{suffix.Replace('.', '-')}";
    }
}
