namespace ChessLite.Tests;

public sealed record Chess960PerftCase(string Label, string Fen, IReadOnlyList<(int Depth, long Nodes)> NodeCounts)
{
    private const string LabelOpcode = "c0 \"";

    public static IEnumerable<Func<Chess960PerftCase>> All()
    {
        return File.ReadLines(Path.Combine(AppContext.BaseDirectory, "chess960.perft"))
            .Select(Parse)
            .Select(perftCase => (Func<Chess960PerftCase>)(() => perftCase));
    }

    public override string ToString() => Label;

    private static Chess960PerftCase Parse(string line)
    {
        var fields = line.Split(" ;");
        var nodeCounts = fields[1..^1]
            .Select(field => field.Split(' '))
            .Select(operands => (int.Parse(operands[0][1..]), long.Parse(operands[1])))
            .ToArray();
        return new Chess960PerftCase(fields[^1][LabelOpcode.Length..^1], fields[0], nodeCounts);
    }
}
