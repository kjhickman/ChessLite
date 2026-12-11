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

    private readonly HashSet<string>? _listedNames = TryListTableFiles(path);

    public FileInfo? Find(string fileName)
    {
        var couldExist = _listedNames is null || _listedNames.Contains(fileName);
        if (!couldExist)
        {
            return null;
        }

        var file = new FileInfo(Path.Combine(path, fileName));
        return file.Exists ? file : null;
    }

    private static HashSet<string>? TryListTableFiles(string path)
    {
        if (!Directory.Exists(path))
        {
            return [];
        }

        try
        {
            return Directory.EnumerateFiles(path, TableFilePattern, EveryMatchingFile)
                .Select(file => Path.GetFileName(file))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
