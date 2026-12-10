namespace ChessLite.Tests;

public sealed record PerftCase(string Label, string Fen, IReadOnlyList<(int Depth, long Nodes)> NodeCounts)
{
    private const string LabelOpcode = "c0 \"";

    private const string StandardFile = "standard.perft";

    private static readonly string[] Chess960Files = ["chess960.perft", "chess960-ethereal.perft"];

    public static IEnumerable<Func<PerftCase>> All() => Load([StandardFile, .. Chess960Files]);

    public static IEnumerable<Func<PerftCase>> Standard() => Load([StandardFile]);

    public static IEnumerable<Func<PerftCase>> Chess960() => Load(Chess960Files);

    public override string ToString() => Label;

    private static IEnumerable<Func<PerftCase>> Load(string[] files)
    {
        return files.SelectMany(file => File.ReadLines(Path.Combine(AppContext.BaseDirectory, file)))
            .Select(Parse)
            .Select(perftCase => (Func<PerftCase>)(() => perftCase));
    }

    private static PerftCase Parse(string line)
    {
        var fields = line.Split(" ;");
        var nodeCounts = fields[1..^1]
            .Select(field => field.Split(' '))
            .Select(operands => (int.Parse(operands[0][1..]), long.Parse(operands[1])))
            .ToArray();
        return new PerftCase(fields[^1][LabelOpcode.Length..^1], fields[0], nodeCounts);
    }
}
