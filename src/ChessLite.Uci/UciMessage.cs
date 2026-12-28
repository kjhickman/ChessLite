using System.Diagnostics.CodeAnalysis;

namespace ChessLite.Uci;

/// <summary>
/// A message an engine sends to a GUI. A GUI reads one with <see cref="TryParse"/>, and an engine creates one and writes
/// its <see cref="ToString"/>.
/// </summary>
/// <remarks>
/// The messages are the sealed records nested here and in <see cref="UciOption"/>. No other type can derive from this one.
/// </remarks>
public abstract record UciMessage
{
    private protected UciMessage()
    {
    }

    /// <summary>Reads a line an engine sent. Does not throw.</summary>
    /// <param name="line">The line, with or without its line break. Words may be separated by any whitespace.</param>
    /// <param name="message">The message, or <see langword="null"/> when the line holds none.</param>
    /// <returns>
    /// <see langword="true"/> if the line holds a message. Otherwise, <see langword="false"/>: its first word names no message,
    /// or is <c>copyprotection</c> or <c>registration</c>, which have no type here, or the line lacks what its message needs,
    /// such as <c>bestmove</c> without a move, or a spin option without a default and limits that can be read.
    /// </returns>
    /// <remarks>
    /// Only the first word can name the message, and names are read in lower case only. Engines also print banners and debug
    /// text, so skipping words as <see cref="UciCommand.TryParse"/> does would find a <c>bestmove</c> inside a sentence. For the
    /// same reason, <c>uciok</c> and <c>readyok</c> count only alone on their line.
    /// </remarks>
    public static bool TryParse(ReadOnlySpan<char> line, [NotNullWhen(true)] out UciMessage? message)
    {
        var words = new LineReader(line);
        message = words.Next() switch
        {
            "info" => Info.Read(words),
            "bestmove" => BestMove.Read(words),
            "readyok" when words.IsAtEnd => new ReadyOk(),
            "uciok" when words.IsAtEnd => new UciOk(),
            "option" => UciOption.Read(words),
            "id" => ReadId(words),
            _ => null,
        };
        return message is not null;
    }

    /// <summary>Writes the message as the line an engine sends, without a line break at its end.</summary>
    /// <returns>Always one line. A line break inside a text is written as a space.</returns>
    public sealed override string ToString() => Write().ReplaceLineEndings(" ");

    private protected abstract string Write();

    private static UciMessage? ReadId(LineReader words)
    {
        var field = words.Next();
        if (words.IsAtEnd)
        {
            return null;
        }

        return field switch
        {
            "name" => new IdName(words.Rest.ToString()),
            "author" => new IdAuthor(words.Rest.ToString()),
            _ => null,
        };
    }

    /// <summary><c>id name</c>: the engine's name.</summary>
    /// <param name="Name">The name, with its version if the engine gives one.</param>
    public sealed record IdName(string Name) : UciMessage
    {
        private protected override string Write() => new LineWriter("id").Field("name", Name).ToString();
    }

    /// <summary><c>id author</c>: who wrote the engine.</summary>
    /// <param name="Author">The author or authors, as one text.</param>
    public sealed record IdAuthor(string Author) : UciMessage
    {
        private protected override string Write() => new LineWriter("id").Field("author", Author).ToString();
    }

    /// <summary><c>uciok</c>: the engine has sent its name and every option.</summary>
    public sealed record UciOk : UciMessage
    {
        private protected override string Write() => "uciok";
    }

    /// <summary><c>readyok</c>: the answer to <see cref="UciCommand.IsReady"/>.</summary>
    public sealed record ReadyOk : UciMessage
    {
        private protected override string Write() => "readyok";
    }

    /// <summary><c>bestmove</c>: ends a search.</summary>
    /// <param name="Move">
    /// The move as the engine wrote it. An engine with no move writes <c>0000</c>, and some write <c>(none)</c>.
    /// <see cref="Position.TryParseUciMove(ReadOnlySpan{char}, bool, out ChessLite.Move)"/> reads a move and rejects both.
    /// </param>
    /// <param name="Ponder">The reply the engine expects and would ponder on, or <see langword="null"/> when it gave none.</param>
    public sealed record BestMove(string Move, string? Ponder = null) : UciMessage
    {
        internal static BestMove? Read(LineReader words)
        {
            var move = words.Next();
            if (move is "" or "ponder")
            {
                return null;
            }

            var ponder = words.Next() is "ponder" ? words.Next() : default;
            return new BestMove(move.ToString(), ponder is "" or "ponder" ? null : ponder.ToString());
        }

        private protected override string Write() => new LineWriter("bestmove").Word(Move).Field("ponder", Ponder).ToString();
    }

    /// <summary>
    /// <c>info</c>: what the engine reports of its search. A property is <see langword="null"/>, or an empty list, when the
    /// line does not give it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Fields are written in this order: <c>depth</c>, <c>seldepth</c>, <c>multipv</c>, <c>score</c>, <c>nodes</c>, <c>nps</c>,
    /// <c>time</c>, <c>hashfull</c>, <c>tbhits</c>, <c>currmove</c>, <c>currmovenumber</c>, <c>pv</c>, <c>string</c>. They are
    /// read in any order. <c>currline</c>, <c>refutation</c>, <c>cpuload</c>, <c>sbhits</c> and <c>wdl</c> have no property,
    /// and are skipped with their values. So is any other word that is neither a field nor the value of one.
    /// </para>
    /// <para>
    /// A number that does not fit its property is not read, and neither is text that is not a number. The property keeps the
    /// value an earlier field of that name gave it, or stays <see langword="null"/>, and the rest of the line is still read.
    /// <c>multipv</c> is the exception: a line with a <c>multipv</c> that has no readable value holds no message, because the
    /// rank of its variation is unknown.
    /// </para>
    /// <para>
    /// Outside <c>string</c>, the name of a field is never read as the value of another, so <c>score cp nodes 5</c> gives
    /// <see cref="Nodes"/> and no <see cref="Score"/>.
    /// </para>
    /// </remarks>
    public sealed record Info : UciMessage
    {
        /// <summary>The search depth in plies.</summary>
        public int? Depth { get; init; }

        /// <summary>The deepest line searched, in plies.</summary>
        public int? SelectiveDepth { get; init; }

        /// <summary>
        /// The rank of this line among those reported side by side, with 1 the best. Not checked, so it is below 1 when the engine
        /// sends such a number.
        /// </summary>
        public int? MultiPv { get; init; }

        /// <summary>
        /// The evaluation, from the point of view of the side to move. When a line gives both <c>cp</c> and <c>mate</c>, this is
        /// the mate.
        /// </summary>
        public UciScore? Score { get; init; }

        /// <summary>The number of nodes searched.</summary>
        public long? Nodes { get; init; }

        /// <summary>The number of nodes searched each second.</summary>
        public long? NodesPerSecond { get; init; }

        /// <summary>The time spent on the search. Written in whole milliseconds, without the fraction of a millisecond.</summary>
        public TimeSpan? Time { get; init; }

        /// <summary>How full the hash table is, in permille.</summary>
        public int? HashFull { get; init; }

        /// <summary>The number of positions found in endgame tablebases.</summary>
        public long? TablebaseHits { get; init; }

        /// <summary>The root move being searched, as the engine wrote it.</summary>
        public string? CurrentMove { get; init; }

        /// <summary>The number of <see cref="CurrentMove"/> among the root moves, from 1.</summary>
        public int? CurrentMoveNumber { get; init; }

        /// <summary>
        /// The principal variation, as the engine wrote it. The moves are not checked. The name of any field ends it, including a
        /// field with no property here.
        /// </summary>
        public IReadOnlyList<string> Pv { get; init; } = [];

        /// <summary>The free text after <c>string</c>, which takes the rest of the line.</summary>
        public string? Text { get; init; }

        internal static Info? Read(LineReader words)
        {
            int? depth = null, selectiveDepth = null, multiPv = null, hashFull = null, currentMoveNumber = null;
            int? centipawns = null, mate = null;
            long? nodes = null, nodesPerSecond = null, tablebaseHits = null;
            TimeSpan? time = null;
            string? currentMove = null, text = null;
            var bound = UciBound.Exact;
            var pv = default(LineReader);
            var pvLength = 0;
            ReadOnlySpan<char> lastField = default;
            while (!words.IsAtEnd)
            {
                var word = words.Next();
                switch (word)
                {
                    case "depth":
                        depth = words.Int() ?? depth;
                        break;
                    case "seldepth":
                        selectiveDepth = words.Int() ?? selectiveDepth;
                        break;
                    case "multipv":
                        if (words.Int() is not { } rank)
                        {
                            return null;
                        }

                        multiPv = rank;
                        break;
                    case "cp":
                        centipawns = words.Int(min: -int.MaxValue) ?? centipawns;
                        break;
                    case "mate":
                        mate = words.Int(min: -int.MaxValue) ?? mate;
                        break;
                    case "lowerbound":
                        bound = UciBound.Lower;
                        break;
                    case "upperbound":
                        bound = UciBound.Upper;
                        break;
                    case "nodes":
                        nodes = words.Number() ?? nodes;
                        break;
                    case "nps":
                        nodesPerSecond = words.Number() ?? nodesPerSecond;
                        break;
                    case "time":
                        time = words.Milliseconds() ?? time;
                        break;
                    case "hashfull":
                        hashFull = words.Int() ?? hashFull;
                        break;
                    case "tbhits":
                        tablebaseHits = words.Number() ?? tablebaseHits;
                        break;
                    case "currmovenumber":
                        currentMoveNumber = words.Int() ?? currentMoveNumber;
                        break;
                    case "pv":
                        pv = words;
                        pvLength = 0;
                        break;
                    case "string":
                        text = words.Rest.ToString();
                        words = default;
                        break;
                    case "score" or "currmove" or "currline" or "refutation" or "cpuload" or "sbhits" or "wdl":
                        break;
                    default:
                        if (lastField is "pv")
                        {
                            pvLength++;
                        }
                        else if (lastField is "currmove")
                        {
                            currentMove = word.ToString();
                            lastField = default;
                        }

                        continue;
                }

                lastField = word;
            }

            return new Info
            {
                Depth = depth,
                SelectiveDepth = selectiveDepth,
                MultiPv = multiPv,
                Score = mate is { } moves ? UciScore.MateIn(moves, bound)
                    : centipawns is { } value ? UciScore.Centipawns(value, bound)
                    : null,
                Nodes = nodes,
                NodesPerSecond = nodesPerSecond,
                Time = time,
                HashFull = hashFull,
                TablebaseHits = tablebaseHits,
                CurrentMove = currentMove,
                CurrentMoveNumber = currentMoveNumber,
                Pv = pv.Next(pvLength),
                Text = text,
            };
        }

        private protected override string Write()
        {
            var line = new LineWriter("info")
                .Field("depth", Depth)
                .Field("seldepth", SelectiveDepth)
                .Field("multipv", MultiPv);
            if (Score is { } score)
            {
                line.Word("score")
                    .Field(score.IsMate ? "mate" : "cp", score.Value)
                    .Flag("lowerbound", score.Bound == UciBound.Lower)
                    .Flag("upperbound", score.Bound == UciBound.Upper);
            }

            return line
                .Field("nodes", Nodes)
                .Field("nps", NodesPerSecond)
                .Field("time", Time?.Ticks / TimeSpan.TicksPerMillisecond)
                .Field("hashfull", HashFull)
                .Field("tbhits", TablebaseHits)
                .Field("currmove", CurrentMove)
                .Field("currmovenumber", CurrentMoveNumber)
                .Field("pv", Pv)
                .Field("string", Text)
                .ToString();
        }
    }
}
