using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using ChessLite.Parsing;

namespace ChessLite.Uci;

/// <summary>
/// A command a GUI sends to an engine. An engine reads one with <see cref="TryParse"/>, and a GUI creates one and writes
/// its <see cref="ToString"/>.
/// </summary>
/// <remarks>The commands are the sealed records nested here. No other type can derive from this one.</remarks>
public abstract record UciCommand
{
    private const int LongestLoweredWord = 16;

    private protected UciCommand()
    {
    }

    /// <summary>Reads a line a GUI sent. Does not throw.</summary>
    /// <param name="line">The line, with or without its line break. Words may be separated by any whitespace.</param>
    /// <param name="command">The command, or <see langword="null"/> when the line holds none that can be read.</param>
    /// <returns>
    /// <see langword="true"/> if the line holds a command. Otherwise, <see langword="false"/>: the line names no command, its
    /// command is <c>debug</c> or <c>register</c>, which have no type here, or it lacks what its command needs, such as
    /// <c>setoption</c> without a name, or <c>position</c> without <c>startpos</c> or <c>fen</c>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// Command and field names are read in any case. As UCI asks of engines, unknown words before the command are skipped,
    /// so <c>joho isready</c> is <see cref="IsReady"/>.
    /// </para>
    /// <para>
    /// An engine with commands of its own, such as <c>bench</c> or <c>d</c>, looks for them in the line first and calls this
    /// method for every other line.
    /// </para>
    /// </remarks>
    public static bool TryParse(ReadOnlySpan<char> line, [NotNullWhen(true)] out UciCommand? command)
    {
        var words = new LineReader(line);
        Span<char> buffer = stackalloc char[LongestLoweredWord];
        while (!words.IsAtEnd)
        {
            switch (Lower(words.Next(), buffer))
            {
                case "uci":
                    command = new Uci();
                    break;
                case "isready":
                    command = new IsReady();
                    break;
                case "ucinewgame":
                    command = new NewGame();
                    break;
                case "setoption":
                    command = SetOption.Read(words);
                    break;
                case "position":
                    command = Position.Read(words);
                    break;
                case "go":
                    command = Go.Read(words);
                    break;
                case "stop":
                    command = new Stop();
                    break;
                case "ponderhit":
                    command = new PonderHit();
                    break;
                case "quit":
                    command = new Quit();
                    break;
                case "debug" or "register":
                    command = null;
                    break;
                default:
                    continue;
            }

            return command is not null;
        }

        command = null;
        return false;
    }

    /// <summary>Writes the command as the line a GUI sends, without a line break at its end.</summary>
    /// <returns>Always one line. A line break inside a name or a value is written as a space, so no text can add a command.</returns>
    public sealed override string ToString() => Write().ReplaceLineEndings(" ");

    private protected abstract string Write();

    private static ReadOnlySpan<char> Lower(ReadOnlySpan<char> word, Span<char> buffer) =>
        word.Length <= buffer.Length ? buffer[..word.ToLowerInvariant(buffer)] : word;

    private static bool Is(ReadOnlySpan<char> word, string name) => word.Equals(name, StringComparison.OrdinalIgnoreCase);

    /// <summary><c>uci</c>: asks the engine to name itself, declare its options and answer <see cref="UciMessage.UciOk"/>.</summary>
    public sealed record Uci : UciCommand
    {
        private protected override string Write() => "uci";
    }

    /// <summary><c>isready</c>: asks the engine to answer <see cref="UciMessage.ReadyOk"/> once it has done everything sent before.</summary>
    public sealed record IsReady : UciCommand
    {
        private protected override string Write() => "isready";
    }

    /// <summary><c>ucinewgame</c>: the next position is from another game.</summary>
    public sealed record NewGame : UciCommand
    {
        private protected override string Write() => "ucinewgame";
    }

    /// <summary><c>stop</c>: ends the search, which the engine answers with <see cref="UciMessage.BestMove"/>.</summary>
    public sealed record Stop : UciCommand
    {
        private protected override string Write() => "stop";
    }

    /// <summary><c>ponderhit</c>: the opponent played the expected move, so the ponder search becomes a normal one.</summary>
    public sealed record PonderHit : UciCommand
    {
        private protected override string Write() => "ponderhit";
    }

    /// <summary><c>quit</c>: ends the engine.</summary>
    public sealed record Quit : UciCommand
    {
        private protected override string Write() => "quit";
    }

    /// <summary><c>setoption</c>: sets an option, or presses a button.</summary>
    /// <param name="Name">
    /// The option's name, read with one space between its words. <see cref="UciOption.Matches"/> compares it as UCI does, in
    /// any case.
    /// </param>
    /// <param name="Value">
    /// The value, or <see langword="null"/> for a button. The empty string is written as <c>&lt;empty&gt;</c>, and
    /// <c>&lt;empty&gt;</c> is read as the empty string. Reading keeps the whitespace inside a value and drops it at both ends.
    /// </param>
    public sealed record SetOption(string Name, string? Value) : UciCommand
    {
        internal static SetOption? Read(LineReader words)
        {
            _ = words.TextUntil(static word => Is(word, "name"));
            words.Next();
            var name = words.TextUntil(static word => Is(word, "value"));
            if (name is "")
            {
                return null;
            }

            if (words.IsAtEnd)
            {
                return new SetOption(name, null);
            }

            words.Next();
            return new SetOption(name, words.Rest is LineWriter.EmptyText ? "" : words.Rest.ToString());
        }

        private protected override string Write() =>
            new LineWriter("setoption").Field("name", Name).Field("value", Value is "" ? LineWriter.EmptyText : Value).ToString();
    }

    /// <summary><c>position</c>: the position to search, as a start and the moves played from it.</summary>
    /// <remarks>
    /// A GUI creates one from a position and its moves. An engine sets up its game with <see cref="TrySetUp"/>. The FEN and
    /// the text of the moves have no property. A line is read without the words between <c>startpos</c> and <c>moves</c>, and
    /// its moves are written back as they were sent.
    /// </remarks>
    public sealed record Position : UciCommand
    {
        private static readonly string StandardFen = Fen.Format(new ChessLite.Position());

        private readonly string _setup;

        private Position(string setup) => _setup = setup;

        /// <summary>Creates the command that sends <paramref name="start"/> and the moves played from it.</summary>
        /// <param name="start">
        /// The position before the first of <paramref name="moves"/>, not the one they lead to. The standard starting position is
        /// written as <c>startpos</c>, any other as its FEN.
        /// </param>
        /// <param name="moves">The moves played from <paramref name="start"/>, first to last. They are not checked.</param>
        /// <param name="chess960">
        /// Whether the engine's <c>UCI_Chess960</c> option is on, so each castle is written as the king taking its own rook.
        /// </param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="start"/> is <see langword="null"/>.</exception>
        /// <remarks>Copies what it needs, so later changes to <paramref name="start"/> do not change the command.</remarks>
        public Position(ChessLite.Position start, ReadOnlySpan<Move> moves, bool chess960)
        {
            ArgumentNullException.ThrowIfNull(start);
            var fen = Fen.Format(start);
            var setup = new LineWriter(fen == StandardFen ? "startpos" : $"fen {fen}").Flag("moves", !moves.IsEmpty);
            foreach (var move in moves)
            {
                setup.Word(Parsing.Uci.Format(move, chess960));
            }

            _setup = setup.ToString();
        }

        internal static Position? Read(LineReader words)
        {
            var start = words.Next();
            var hasFen = Is(start, "fen");
            if (hasFen ? words.IsAtEnd : !Is(start, "startpos"))
            {
                return null;
            }

            var text = words.TextUntil(static word => Is(word, "moves"));
            var setup = new LineWriter(hasFen ? $"fen {text}".TrimEnd() : "startpos").Flag("moves", !words.IsAtEnd);
            words.Next();
            while (!words.IsAtEnd)
            {
                setup.Word(words.Next());
            }

            return new Position(setup.ToString());
        }

        /// <summary>Resets a game to the start this command holds and plays its moves.</summary>
        /// <param name="game">
        /// The game to set up. It is unchanged when the FEN is bad. When a move is illegal, it holds every move before that one.
        /// </param>
        /// <param name="chess960">Whether the engine's <c>UCI_Chess960</c> option is on, so castles are read as the king taking its own rook.</param>
        /// <param name="problem">
        /// What is wrong, to report as <see cref="UciMessage.Info.Text"/>: <c>illegal move: </c> and the first illegal move as the
        /// GUI wrote it, or the message of the exception <see cref="Fen.Parse"/> throws for the FEN. <see langword="null"/> when
        /// everything was applied.
        /// </param>
        /// <returns><see langword="true"/> if the start and every move were applied. Otherwise, <see langword="false"/>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="game"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Moves are read in any case. Calling it again gives the same game, whatever was played on it in between.
        /// </remarks>
        public bool TrySetUp(Game game, bool chess960, [NotNullWhen(false)] out string? problem)
        {
            ArgumentNullException.ThrowIfNull(game);
            var words = new LineReader(_setup);
            var hasFen = words.Next() is "fen";
            var text = words.TextUntil(static word => word is "moves");
            words.Next();
            var fen = hasFen ? text : StandardFen;
            if (!game.TryResetPosition(fen))
            {
                problem = ProblemOf(fen);
                return false;
            }

            Span<char> buffer = stackalloc char[LongestLoweredWord];
            while (!words.IsAtEnd)
            {
                var word = words.Next();
                if (!game.Position.TryParseUciMove(Lower(word, buffer), chess960, out var move))
                {
                    problem = $"illegal move: {word}";
                    return false;
                }

                game.MakeMoveUnchecked(move);
            }

            problem = null;
            return true;
        }

        private static string ProblemOf(string fen)
        {
            try
            {
                Fen.Parse(fen);
            }
            catch (Exception exception) when (exception is FormatException or PositionValidationException)
            {
                return exception.Message;
            }

            throw new UnreachableException();
        }

        private protected override string Write() => $"position {_setup}";
    }

    /// <summary><c>go</c>: starts a search. With no property set it is a plain <c>go</c>.</summary>
    /// <remarks>
    /// <para>
    /// Fields are written in this order: <c>ponder</c>, <c>infinite</c>, <c>perft</c>, <c>wtime</c>, <c>btime</c>, <c>winc</c>,
    /// <c>binc</c>, <c>movestogo</c>, <c>movetime</c>, <c>depth</c>, <c>nodes</c>, <c>mate</c>, <c>searchmoves</c>. A property
    /// that is <see langword="null"/>, <see langword="false"/> or empty is left out. Fields are read in any order, and a word
    /// that is neither a field nor the value of one is skipped.
    /// </para>
    /// <para>
    /// A number that does not fit its property is not read, and neither is text that is not a number. The rest of the command is
    /// still read. When a field repeats, the last number that can be read counts, and the property stays <see langword="null"/>
    /// when there is none. A number is kept as sent, even when it is below 1, so an engine applies its own limits.
    /// </para>
    /// </remarks>
    public sealed record Go : UciCommand
    {
        /// <summary>Whether to search on the opponent's time, until <see cref="PonderHit"/> or <see cref="Stop"/>.</summary>
        public bool Ponder { get; init; }

        /// <summary>Whether to search until <see cref="Stop"/>.</summary>
        public bool Infinite { get; init; }

        /// <summary>
        /// The depth, in plies, to count legal move sequences to instead of searching. UCI does not define <c>go perft</c>. It is
        /// an extension that several engines share.
        /// </summary>
        public int? Perft { get; init; }

        /// <summary>White's time left, in milliseconds. May be zero or below.</summary>
        public long? WhiteTimeMilliseconds { get; init; }

        /// <summary>Black's time left, in milliseconds. May be zero or below.</summary>
        public long? BlackTimeMilliseconds { get; init; }

        /// <summary>White's increment for each move, in milliseconds.</summary>
        public long? WhiteIncrementMilliseconds { get; init; }

        /// <summary>Black's increment for each move, in milliseconds.</summary>
        public long? BlackIncrementMilliseconds { get; init; }

        /// <summary>The number of moves until the next time control.</summary>
        public int? MovesToGo { get; init; }

        /// <summary>The exact time to search for, in milliseconds.</summary>
        public long? MoveTimeMilliseconds { get; init; }

        /// <summary>The depth to search to, in plies.</summary>
        public int? Depth { get; init; }

        /// <summary>The number of nodes to search.</summary>
        public long? Nodes { get; init; }

        /// <summary>The number of moves to find a mate in.</summary>
        public int? Mate { get; init; }

        /// <summary>
        /// The moves to restrict the search to, or empty for all. They are read in lower case, as
        /// <see cref="ChessLite.Position.TryParseUciMove(ReadOnlySpan{char}, bool, out Move)"/> needs them, and are not checked:
        /// one may be illegal, or not a move at all. The name of any other field ends the list, and a second <c>searchmoves</c>
        /// adds to it.
        /// </summary>
        public IReadOnlyList<string> SearchMoves { get; init; } = [];

        internal static Go Read(LineReader words)
        {
            bool ponder = false, infinite = false;
            long? whiteTime = null, blackTime = null, whiteIncrement = null, blackIncrement = null, moveTime = null, nodes = null;
            int? perft = null, movesToGo = null, depth = null, mate = null;
            List<string>? searchMoves = null;
            var isInSearchMoves = false;
            Span<char> buffer = stackalloc char[LongestLoweredWord];
            while (!words.IsAtEnd)
            {
                var word = words.Next();
                var name = Lower(word, buffer);
                switch (name)
                {
                    case "ponder":
                        ponder = true;
                        break;
                    case "infinite":
                        infinite = true;
                        break;
                    case "perft":
                        perft = words.Int() ?? perft;
                        break;
                    case "wtime":
                        whiteTime = words.Number() ?? whiteTime;
                        break;
                    case "btime":
                        blackTime = words.Number() ?? blackTime;
                        break;
                    case "winc":
                        whiteIncrement = words.Number() ?? whiteIncrement;
                        break;
                    case "binc":
                        blackIncrement = words.Number() ?? blackIncrement;
                        break;
                    case "movestogo":
                        movesToGo = words.Int() ?? movesToGo;
                        break;
                    case "movetime":
                        moveTime = words.Number() ?? moveTime;
                        break;
                    case "depth":
                        depth = words.Int() ?? depth;
                        break;
                    case "nodes":
                        nodes = words.Number() ?? nodes;
                        break;
                    case "mate":
                        mate = words.Int() ?? mate;
                        break;
                    case "searchmoves":
                        break;
                    default:
                        if (isInSearchMoves)
                        {
                            (searchMoves ??= []).Add(word.ToString().ToLowerInvariant());
                        }

                        continue;
                }

                isInSearchMoves = name is "searchmoves";
            }

            return new Go
            {
                Ponder = ponder,
                Infinite = infinite,
                Perft = perft,
                WhiteTimeMilliseconds = whiteTime,
                BlackTimeMilliseconds = blackTime,
                WhiteIncrementMilliseconds = whiteIncrement,
                BlackIncrementMilliseconds = blackIncrement,
                MovesToGo = movesToGo,
                MoveTimeMilliseconds = moveTime,
                Depth = depth,
                Nodes = nodes,
                Mate = mate,
                SearchMoves = searchMoves?.ToArray() ?? [],
            };
        }

        private protected override string Write() => new LineWriter("go")
            .Flag("ponder", Ponder)
            .Flag("infinite", Infinite)
            .Field("perft", Perft)
            .Field("wtime", WhiteTimeMilliseconds)
            .Field("btime", BlackTimeMilliseconds)
            .Field("winc", WhiteIncrementMilliseconds)
            .Field("binc", BlackIncrementMilliseconds)
            .Field("movestogo", MovesToGo)
            .Field("movetime", MoveTimeMilliseconds)
            .Field("depth", Depth)
            .Field("nodes", Nodes)
            .Field("mate", Mate)
            .Field("searchmoves", SearchMoves)
            .ToString();
    }
}
