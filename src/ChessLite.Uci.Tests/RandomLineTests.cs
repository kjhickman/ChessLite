namespace ChessLite.Uci.Tests;

public class RandomLineTests
{
    private const int LineCount = 300_000;
    private const int MostWords = 14;

    private static readonly string[] MessageWords =
    [
        "info", "depth", "seldepth", "multipv", "score", "cp", "mate", "lowerbound", "upperbound", "nodes", "nps", "time", "hashfull", "tbhits",
        "currmove", "currmovenumber", "pv", "string", "wdl", "currline", "bestmove", "ponder", "id", "name", "author", "uciok", "readyok",
        "option", "type", "spin", "combo", "button", "check", "default", "min", "max", "var", "true",
    ];

    private static readonly string[] MessageStarts =
        ["info", "info", "info", "option name X type", "option name Clear Hash type", "bestmove", "id name", "id"];

    private static readonly string[] CommandWords =
    [
        "uci", "isready", "ucinewgame", "stop", "ponderhit", "quit", "debug", "register", "setoption", "name", "value", "position", "startpos",
        "fen", "moves", "go", "ponder", "infinite", "perft", "wtime", "btime", "winc", "binc", "movestogo", "movetime", "depth", "nodes", "mate",
        "searchmoves", "SEARCHMOVES", "Depth", "8/8/8/8/8/8/8/8", "4k3/8/8/8/8/8/8/4K3", "w", "b", "KQkq", "joho",
    ];

    private static readonly string[] CommandStarts =
        ["go", "go", "go searchmoves", "position startpos moves", "position fen", "position fen 4k3/8/8/8/8/8/8/4K3 w - - 0 1 moves", "setoption name X value", "setoption name", "joho"];

    private static readonly string[] Values =
    [
        "e2e4", "e7e5", "e1e2", "a7a8Q", "0000", "<empty>", "0", "1", "-1", "+7", "007", "2147483648", "-2147483648", "9223372036854775807",
        "99999999999999999999", "-99999999999999999999", "922337203685478", "-", "+", "",
    ];

    private static readonly string[] Separators =
        [" ", " ", " ", " ", " ", " ", "  ", "\t", "\n", "\r\n", "\r", "\f", "\u0085", "\u2028", "\u2029", "\u00a0"];

    [Test]
    public async Task TryParse_RandomMessageLines_NeverThrowsAndWritesOneLineThatReadsBackTheSame()
    {
        var random = new Random(20261227);

        var (read, problems) = ReadAndWrite(
            () => RandomLine(random, MessageStarts, MessageWords),
            line => UciMessage.TryParse(line, out var message) ? message.ToString() : null);

        await Assert.That(problems).IsEmpty();
        await Assert.That(read).IsGreaterThan(LineCount / 4);
    }

    [Test]
    public async Task TryParse_RandomCommandLines_NeverThrowsAndWritesOneLineThatReadsBackTheSame()
    {
        var random = new Random(20261227);

        var (read, problems) = ReadAndWrite(
            () => RandomLine(random, CommandStarts, CommandWords),
            line => UciCommand.TryParse(line, out var command) ? command.ToString() : null);

        await Assert.That(problems).IsEmpty();
        await Assert.That(read).IsGreaterThan(LineCount / 4);
    }

    [Test]
    public async Task TrySetUp_RandomPositionLines_NeverThrowsAndReportsAProblemExactlyWhenItFails()
    {
        var random = new Random(20261227);
        var game = new Game();
        var setUp = 0;
        var refused = 0;
        for (var i = 0; i < LineCount / 10; i++)
        {
            if (UciCommand.TryParse(RandomLine(random, CommandStarts, CommandWords), out var command) && command is UciCommand.Position position)
            {
                var isSetUp = position.TrySetUp(game, chess960: i % 2 == 0, out var problem);
                await Assert.That(problem is null).IsEqualTo(isSetUp);
                _ = isSetUp ? setUp++ : refused++;
            }
        }

        await Assert.That(setUp).IsGreaterThan(0);
        await Assert.That(refused).IsGreaterThan(0);
    }

    private static (int Read, List<string> Problems) ReadAndWrite(Func<string> nextLine, Func<string, string?> readAndWrite)
    {
        var problems = new List<string>();
        var read = 0;
        for (var i = 0; i < LineCount; i++)
        {
            var line = nextLine();
            if (readAndWrite(line) is not { } written)
            {
                continue;
            }

            read++;
            if (written.AsSpan().ContainsAny("\r\n\f\u0085\u2028\u2029"))
            {
                problems.Add($"'{line}' was written with a line break: '{written}'");
            }

            if (readAndWrite(written) is var again && again != written)
            {
                problems.Add($"'{line}' was written as '{written}', and that as '{again}'");
            }
        }

        return (read, problems);
    }

    private static string RandomLine(Random random, string[] starts, string[] words)
    {
        var line = random.Next(4) == 0 ? "" : starts[random.Next(starts.Length)];
        for (var count = random.Next(MostWords); count > 0; count--)
        {
            line += Separators[random.Next(Separators.Length)] + random.Next(8) switch
            {
                0 => RandomWord(random),
                < 4 => Values[random.Next(Values.Length)],
                _ => words[random.Next(words.Length)],
            };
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
