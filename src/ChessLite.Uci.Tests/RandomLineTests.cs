namespace ChessLite.Uci.Tests;

public class RandomLineTests
{
    private const int LineCount = 300_000;
    private const int MostWords = 14;

    private static readonly string[] Words =
    [
        "info", "depth", "seldepth", "multipv", "score", "cp", "mate", "lowerbound", "upperbound", "nodes", "nps", "time", "hashfull", "tbhits",
        "currmove", "currmovenumber", "pv", "string", "wdl", "currline", "bestmove", "ponder", "id", "name", "author", "uciok", "readyok",
        "option", "type", "spin", "combo", "button", "check", "default", "min", "max", "var", "<empty>", "true",
        "e2e4", "e7e5", "a7a8Q", "0000", "0", "1", "-1", "+7", "007", "2147483648", "-2147483648", "9223372036854775807", "99999999999999999999",
        "-99999999999999999999", "922337203685478", "-", "+", "",
    ];

    private static readonly string[] FirstWords = ["info", "info", "info", "option name X type", "option name Clear Hash type", "bestmove", "id name", "id"];

    private static readonly string[] Separators = [" ", " ", " ", " ", " ", " ", "  ", "\t", "\n", "\r\n", "\r", "\f", "\u0085", "\u2028", "\u2029", "\u00a0"];

    [Test]
    public async Task TryParse_RandomLines_NeverThrowsAndWritesOneLineThatReadsBackTheSame()
    {
        var random = new Random(20261227);
        var problems = new List<string>();
        var read = 0;
        for (var i = 0; i < LineCount; i++)
        {
            var line = RandomLine(random);
            if (UciMessage.TryParse(line, out var message))
            {
                read++;
                Check(line, message.ToString(), text => UciMessage.TryParse(text, out var again) ? again.ToString() : null, problems);
            }
        }

        await Assert.That(problems).IsEmpty();
        await Assert.That(read).IsGreaterThan(LineCount / 4);
    }

    private static void Check(string line, string written, Func<string, string?> writeAgain, List<string> problems)
    {
        if (written.AsSpan().ContainsAny("\r\n\f\u0085\u2028\u2029"))
        {
            problems.Add($"'{line}' was written with a line break: '{written}'");
        }

        if (writeAgain(written) is var again && again != written)
        {
            problems.Add($"'{line}' was written as '{written}', and that as '{again}'");
        }
    }

    private static string RandomLine(Random random)
    {
        var line = random.Next(4) == 0 ? "" : FirstWords[random.Next(FirstWords.Length)];
        for (var count = random.Next(MostWords); count > 0; count--)
        {
            line += Separators[random.Next(Separators.Length)] + (random.Next(8) == 0 ? RandomWord(random) : Words[random.Next(Words.Length)]);
        }

        return line;
    }

    private static string RandomWord(Random random) =>
        string.Create(random.Next(1, 6), random, static (word, random) =>
        {
            foreach (ref var character in word)
            {
                character = (char)random.Next(random.Next(4) == 0 ? char.MaxValue + 1 : 128);
            }
        });
}
