using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using ChessLite.State;

namespace ChessLite.Parsing;

/// <summary>
/// Represents one game read by <see cref="Pgn.ReadGames"/>: its tag pairs, available immediately, and its
/// movetext, matched only when <see cref="Parse"/> or <see cref="TryParse"/> is called.
/// </summary>
/// <remarks>
/// An entry is immutable, and each parse builds its own game, so entries can be parsed on several threads.
/// </remarks>
public sealed class PgnEntry
{
    private readonly string _text;
    private readonly int _movetextStart;
    private readonly Dictionary<string, string>? _rawHeaders;
    private readonly ReadOnlyDictionary<string, string> _headers;
    private readonly PgnError _tagError;

    internal PgnEntry(string text, int movetextStart, Dictionary<string, string>? headers, PgnError tagError)
    {
        _text = text;
        _movetextStart = movetextStart;
        _rawHeaders = headers;
        _headers = headers is null ? ReadOnlyDictionary<string, string>.Empty : new ReadOnlyDictionary<string, string>(headers);
        _tagError = tagError;
    }

    /// <summary>
    /// Gets the game's tag pairs as written in its tag section.
    /// </summary>
    /// <remarks>
    /// The tags are not normalized: a missing <c>Result</c> tag stays missing, and a <c>FEN</c> value is the
    /// source text, which is not validated. When a tag name repeats, the first value is kept. A well-formed tag
    /// pair that makes <see cref="Parse"/> fail, such as a <c>Variant</c> other than <c>Standard</c>,
    /// <c>Chess960</c>, or <c>Fischerandom</c>, is still listed, and a malformed one is left out.
    /// </remarks>
    public IReadOnlyDictionary<string, string> Headers => _headers;

    /// <summary>
    /// Matches the game's moves and creates its record, with the same rules as <see cref="Pgn.Parse"/>.
    /// </summary>
    /// <returns>The game's record, whose <see cref="PgnRecord.Headers"/> are normalized.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the game's tags, movetext, or SAN moves are invalid, with a message as <see cref="Pgn.Parse"/> gives
    /// and no <see cref="ArgumentException.ParamName"/>.
    /// </exception>
    /// <exception cref="NotSupportedException">Thrown when the tags specify an unsupported chess variant.</exception>
    /// <exception cref="PositionValidationException">Thrown when the <c>FEN</c> tag is not a playable position.</exception>
    public PgnRecord Parse()
    {
        if (!TryBuild(describeErrors: true, out var record, out var error))
        {
            throw error.ToException(paramName: null);
        }

        return record;
    }

    /// <summary>
    /// Attempts to match the game's moves and create its record.
    /// </summary>
    /// <param name="record">The game's record if successful, otherwise <c>null</c>.</param>
    /// <returns><c>true</c> if the game parsed; otherwise, <c>false</c>.</returns>
    /// <remarks>Does not throw.</remarks>
    public bool TryParse([NotNullWhen(true)] out PgnRecord? record)
    {
        return TryBuild(describeErrors: false, out record, out _);
    }

    private bool TryBuild(bool describeErrors, [NotNullWhen(true)] out PgnRecord? record, out PgnError error)
    {
        if (!_tagError.IsNone)
        {
            record = null;
            error = _tagError;
            return false;
        }

        var headers = _rawHeaders is null ? null : new Dictionary<string, string>(_rawHeaders, StringComparer.Ordinal);
        return PgnParser.TryBuild(
            headers,
            _text,
            _movetextStart,
            skipEscapeLines: false,
            describeErrors,
            out record,
            out error);
    }
}
