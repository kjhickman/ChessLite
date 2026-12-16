using System.Diagnostics.CodeAnalysis;
using System.IO.Enumeration;

namespace ChessLite.Syzygy;

internal sealed class SyzygyDirectory(string path)
{
    private const string TableFilePattern = "*.rtb?";

    private static readonly EnumerationOptions EveryMatchingFile = new()
    {
        MatchCasing = MatchCasing.CaseInsensitive,
        AttributesToSkip = FileAttributes.None,
        IgnoreInaccessible = false,
    };

    private readonly Dictionary<string, long>? _listedLengths = TryListTableFiles(path);

    public bool TryFind(ReadOnlySpan<char> fileName, [NotNullWhen(true)] out string? fullName, out long length)
    {
        if (_listedLengths is not null)
        {
            if (!_listedLengths.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(fileName, out var listedName, out length))
            {
                fullName = null;
                return false;
            }

            if (fileName.SequenceEqual(listedName))
            {
                fullName = Path.GetFullPath(Path.Join(path, fileName));
                return true;
            }
        }

        var file = new FileInfo(Path.Join(path, fileName));
        if (!file.Exists)
        {
            fullName = null;
            length = 0;
            return false;
        }

        fullName = file.FullName;
        length = file.Length;
        return true;
    }

    private static Dictionary<string, long>? TryListTableFiles(string path)
    {
        if (!Directory.Exists(path))
        {
            return [];
        }

        try
        {
            var files = new FileSystemEnumerable<(string Name, long Length)>(
                path,
                static (ref FileSystemEntry entry) => (entry.FileName.ToString(), entry.Length),
                EveryMatchingFile)
            {
                ShouldIncludePredicate = static (ref FileSystemEntry entry) =>
                    !entry.IsDirectory && FileSystemName.MatchesSimpleExpression(TableFilePattern, entry.FileName, ignoreCase: true),
            };

            var lengths = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            foreach (var (name, length) in files)
            {
                lengths.TryAdd(name, length);
            }

            return lengths;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
