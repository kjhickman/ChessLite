using System.Diagnostics.CodeAnalysis;
using ChessLite.Movement;
using ChessLite.State;

namespace ChessLite.Parsing;

/// <summary>
/// Provides methods to parse Portable Game Notation (PGN).
/// </summary>
public static class Pgn
{
    [ThreadStatic]
    private static Position? t_initialPosition;

    /// <summary>
    /// Creates a <see cref="PgnRecord"/> from a PGN (Portable Game Notation) string.
    /// </summary>
    /// <param name="pgn">The PGN string representing the game.</param>
    /// <returns>A new <see cref="PgnRecord"/> containing the parsed mainline and the comment after each move.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when a tag, the movetext, or a SAN move is invalid. The message names the offending tag or token, and for
    /// the movetext says where it is, such as the ply of a bad move.
    /// </exception>
    /// <exception cref="NotSupportedException">Thrown when the tags specify an unsupported chess variant.</exception>
    /// <exception cref="PositionValidationException">Thrown when the <c>FEN</c> tag is not a playable position.</exception>
    /// <remarks>
    /// Moves are read as <see cref="Position.TryParseSanMove(ReadOnlySpan{char}, out Move)"/> describes. Move numbers use
    /// only ASCII digits. A mainline numeric annotation glyph starts with <c>$</c> followed by one or more ASCII digits.
    /// The decimal value must be from <c>0</c> to <c>255</c>. In a tag value,
    /// <c>\\</c> reads as a backslash and <c>\"</c> as a quote, and any other backslash is kept as written, so
    /// <c>[Site "C:\games"]</c> reads as <c>C:\games</c>. The parser skips lines that start with <c>%</c> outside a
    /// brace comment.
    /// </remarks>
    public static PgnRecord Parse(ReadOnlySpan<char> pgn)
    {
        if (!PgnParser.TryParse(pgn, describeErrors: true, out var record, out var error))
        {
            throw error.ToException(nameof(pgn));
        }

        return record;
    }

    /// <summary>
    /// Attempts to parse a PGN (Portable Game Notation) string into a <see cref="PgnRecord"/>.
    /// </summary>
    /// <param name="pgn">The PGN string representing the game.</param>
    /// <param name="record">The parsed record if successful, otherwise <c>null</c>.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise, <c>false</c>.</returns>
    /// <remarks>Reads <paramref name="pgn"/> as <see cref="Parse"/> does, and does not throw.</remarks>
    public static bool TryParse(
        ReadOnlySpan<char> pgn,
        [NotNullWhen(true)] out PgnRecord? record)
    {
        return PgnParser.TryParse(pgn, describeErrors: false, out record, out _);
    }

    /// <summary>
    /// Reads every game in a PGN source, one at a time, in source order.
    /// </summary>
    /// <param name="reader">The source. It is read forward one line at a time and is not disposed.</param>
    /// <returns>
    /// A lazy, single-pass sequence with one <see cref="PgnEntry"/> per game. A malformed game yields an entry
    /// whose <see cref="PgnEntry.TryParse"/> returns <see langword="false"/>, and reading continues where that game ends.
    /// </returns>
    /// <remarks>
    /// <para>
    /// Each game's tag section is read as the game is reached, with tag values read as <see cref="Parse"/> describes.
    /// Its moves are matched only when
    /// <see cref="PgnEntry.Parse"/> or <see cref="PgnEntry.TryParse"/> is called, so listing the headers of every
    /// game builds no position. Memory use is bounded by the longest game, plus the lines the reader holds while it
    /// decides whether a comment closes, not by the source.
    /// </para>
    /// <para>
    /// A game ends at its result token. Outside a brace comment, it also ends at a line whose first non-blank
    /// character is <c>[</c> when that line follows a blank line or the game's movetext is outside any variation.
    /// Comments between games, and lines that start with <c>%</c> outside a comment, are skipped.
    /// </para>
    /// <para>
    /// Inside a brace comment, a line that follows a blank line and whose first non-blank characters are <c>[</c>
    /// but not <c>[%</c> may start the next game after a comment that never closes. The reader holds that line and
    /// the lines after it, and looks at the first brace on each. At a <c>}</c>, the comment closes and the held
    /// lines stay in it. At a <c>{</c>, at a later held line of that kind with no brace, or at the end of the
    /// source, the game ends before the first held line, and the reader reads every held line again as new input.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="reader"/> is <see langword="null"/>.</exception>
    public static IEnumerable<PgnEntry> ReadGames(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return PgnGameReader.Read(reader);
    }

    /// <summary>
    /// Creates an immutable PGN record from a mutable game.
    /// </summary>
    /// <param name="game">The game to snapshot.</param>
    /// <param name="result">
    /// The recorded result, or <see langword="null"/> to infer an automatic result from the game state.
    /// </param>
    /// <param name="headers">Optional PGN headers. Structural headers are normalized from the game and result.</param>
    /// <param name="comments">
    /// Optional comments, one entry per move in the game's history, <see langword="null"/> where a move has none.
    /// Each comment is trimmed, and one that is empty after trimming counts as none. A comment's parts are the
    /// stretches of text between single spaces that have no whitespace on either side. No PGN comment can hold a
    /// part that contains both <c>}</c> and a line break, so in such a part each line break (<c>\r\n</c>,
    /// <c>\r</c>, or <c>\n</c>) becomes one space. Every other part is kept as given, and no comment that
    /// <see cref="Parse"/> returns has such a part. <see cref="Parse"/> of <see cref="Format"/> returns the record's
    /// comments unchanged.
    /// </param>
    /// <returns>An immutable snapshot of the game record.</returns>
    /// <remarks>
    /// When the game starts with a castling right that needs Chess960 geometry, a king off <c>e1</c> or
    /// <c>e8</c> or a castling rook off its corner, the record gets a <c>Variant</c> header of <c>Chess960</c>
    /// so that standard PGN readers do not misread its castles. A <c>Variant</c> header in
    /// <paramref name="headers"/> is kept instead.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="game"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when the game contains a null move or duplicate header, or when <paramref name="comments"/> does not
    /// have exactly one entry per move.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="result"/> is undefined.</exception>
    /// <exception cref="NotSupportedException">Thrown when the headers specify an unsupported chess variant.</exception>
    public static PgnRecord FromGame(
        Game game,
        PgnResult? result = null,
        IEnumerable<KeyValuePair<string, string>>? headers = null,
        IReadOnlyList<string?>? comments = null)
    {
        ArgumentNullException.ThrowIfNull(game);

        var mainline = game.GetMoveArray();
        if (Array.IndexOf(mainline, Move.NullMove) >= 0)
        {
            throw new ArgumentException("PGN records cannot contain null moves.", nameof(game));
        }

        var commentArray = CreateComments(comments, mainline.Length);

        var initialPosition = InitialPositionOf(game);

        var headerCount = headers is not null && headers.TryGetNonEnumeratedCount(out var count) ? count : 0;
        var normalizedHeaders = new Dictionary<string, string>(headerCount + 1, StringComparer.Ordinal);
        if (headers is not null)
        {
            foreach (var header in headers)
            {
                var error = PgnHeader.Check(header.Key, header.Value);
                if (!error.IsNone)
                {
                    throw error.ToException(nameof(headers));
                }

                if (!normalizedHeaders.TryAdd(header.Key, header.Value))
                {
                    throw new ArgumentException($"Duplicate PGN header '{header.Key}'.", nameof(headers));
                }
            }
        }

        var recordedResult = result ?? InferResult(game);
        normalizedHeaders["Result"] = PgnResultCodec.Format(recordedResult);

        if (initialPosition.CastlingLayout != CastlingLayout.Standard)
        {
            normalizedHeaders.TryAdd("Variant", "Chess960");
        }

        PgnHeader.NormalizeSetUp(normalizedHeaders, initialPosition);
        return new PgnRecord(
            initialPosition,
            game.Position.Clone(),
            mainline,
            normalizedHeaders,
            recordedResult,
            commentArray);
    }

    /// <summary>
    /// Formats a complete PGN game record, including headers, the comment after each move, and the final result token.
    /// </summary>
    /// <param name="record">The record to serialize.</param>
    /// <returns>The complete PGN representation of the record.</returns>
    /// <remarks>
    /// <para>
    /// The output always starts with the Seven Tag Roster in this order: <c>Event</c>, <c>Site</c>, <c>Date</c>,
    /// <c>Round</c>, <c>White</c>, <c>Black</c>, and <c>Result</c>. Every record has <c>Result</c>. For each of the
    /// other six that the record does not have, this method writes the PGN unknown value, <c>????.??.??</c> for
    /// <c>Date</c> and <c>?</c> for the rest. All remaining tags follow in ASCII order by tag name.
    /// </para>
    /// <para>
    /// The movetext wraps at 79 characters and breaks only between tokens. A comment too long for a line, or one that
    /// holds both <c>}</c> and a line break, is written as several comments, divided at single spaces, and
    /// <see cref="Parse"/> joins them back into the same comment. A comment's own line breaks are kept. Two kinds of
    /// line can pass 79 characters. Each tag pair is written whole on one line, so a long value such as a
    /// <c>FEN</c> makes a longer line. A comment piece with no space to divide at that does not fit on a line once
    /// its braces are counted gets a line to itself, so a 120-character word in a comment becomes a 122-character
    /// line.
    /// </para>
    /// <para>
    /// <see cref="ReadGames"/> reads the output back as one game, and the output ends with a line break, so
    /// formatted games joined with a line break read back as separate games. The exception is a brace comment with a
    /// blank line followed by a line whose first non-blank characters are <c>[</c> but not <c>[%</c>. If the
    /// comment, from that line on, holds a <c>{</c>, or holds another line of that kind before the line where it
    /// closes, <see cref="ReadGames"/> ends the game before the first such line.
    /// </para>
    /// </remarks>
    public static string Format(PgnRecord record)
    {
        return PgnWriter.Format(record);
    }

    private static Position InitialPositionOf(Game game)
    {
        var position = t_initialPosition ??= new Position(initializeStartingPosition: false);
        game.CopyInitialPositionTo(position);
        return position.Equals(PgnHeader.StartingPosition) ? PgnHeader.StartingPosition : position.Clone();
    }

    private static string?[]? CreateComments(IReadOnlyList<string?>? comments, int plyCount)
    {
        if (comments is null)
        {
            return null;
        }

        if (comments.Count != plyCount)
        {
            throw new ArgumentException("PGN comments must have one entry per mainline move.", nameof(comments));
        }

        string?[]? writable = null;
        for (var ply = 0; ply < plyCount; ply++)
        {
            var comment = comments[ply];
            if (comment is null)
            {
                continue;
            }

            var text = PgnComment.MakeWritable(comment);
            if (text.Length == 0)
            {
                continue;
            }

            writable ??= new string?[plyCount];
            writable[ply] = text;
        }

        return writable;
    }

    private static PgnResult InferResult(Game game)
    {
        var outcome = game.GetOutcome();
        if (outcome is null)
        {
            return PgnResult.Unknown;
        }

        if (outcome.Value.IsDraw)
        {
            return PgnResult.Draw;
        }

        return outcome.Value.Winner == PlayerColor.White
            ? PgnResult.WhiteWins
            : PgnResult.BlackWins;
    }
}

internal static class PgnHeader
{
    private static readonly string[] SupportedVariants = ["Standard", "Chess960", "Fischerandom"];
    internal static readonly Position StartingPosition = new();

    internal static string GetName(ReadOnlySpan<char> name)
    {
        return name switch
        {
            "Event" => "Event",
            "Site" => "Site",
            "Date" => "Date",
            "Round" => "Round",
            "White" => "White",
            "Black" => "Black",
            "Result" => "Result",
            "SetUp" => "SetUp",
            "FEN" => "FEN",
            "Variant" => "Variant",
            _ => name.ToString(),
        };
    }

    internal static string? GetCommonValue(ReadOnlySpan<char> value)
    {
        return value switch
        {
            "?" => "?",
            "-" => "-",
            "*" => "*",
            "1" => "1",
            "1-0" => "1-0",
            "0-1" => "0-1",
            "1/2-1/2" => "1/2-1/2",
            "????.??.??" => "????.??.??",
            _ => null,
        };
    }

    internal static bool IsSetUpNormalized(Dictionary<string, string> headers, Position initialPosition)
    {
        if (initialPosition.Equals(StartingPosition))
        {
            return !headers.ContainsKey("SetUp") && !headers.ContainsKey("FEN");
        }

        return headers.TryGetValue("SetUp", out var setUp) && setUp == "1"
            && headers.TryGetValue("FEN", out var fen) && FenWriter.Matches(initialPosition, fen);
    }

    internal static void NormalizeSetUp(Dictionary<string, string> headers, Position initialPosition)
    {
        if (initialPosition.Equals(StartingPosition))
        {
            headers.Remove("SetUp");
            headers.Remove("FEN");
            return;
        }

        headers["SetUp"] = "1";
        if (!headers.TryGetValue("FEN", out var fen) || !FenWriter.Matches(initialPosition, fen))
        {
            headers["FEN"] = Fen.Format(initialPosition);
        }
    }

    internal static PgnError Check(string? name, string? value)
    {
        if (string.IsNullOrEmpty(name))
        {
            return PgnError.Syntax("PGN header names cannot be empty.");
        }

        foreach (var character in name)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character != '_')
            {
                return PgnError.Syntax($"Invalid PGN header name '{name}'.");
            }
        }

        if (value is null)
        {
            return PgnError.Syntax($"PGN header '{name}' cannot have a null value.");
        }

        foreach (var character in value)
        {
            if (char.IsControl(character))
            {
                return PgnError.Syntax($"PGN header '{name}' contains a control character.");
            }
        }

        if (name.Equals("Variant", StringComparison.Ordinal)
            && !SupportedVariants.Contains(value, StringComparer.OrdinalIgnoreCase))
        {
            return PgnError.NotSupported($"PGN variant '{value}' is not supported.");
        }

        return default;
    }
}
