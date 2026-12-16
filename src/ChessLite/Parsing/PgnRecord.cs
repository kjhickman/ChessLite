using System.Collections.ObjectModel;
using ChessLite.Movement;
using ChessLite.State;

namespace ChessLite.Parsing;

/// <summary>
/// Represents an immutable mainline PGN game record.
/// </summary>
/// <remarks>
/// Numeric annotation glyphs, variations, and comments that do not follow a mainline move
/// (before the first move, inside a variation, or after the result) are not retained.
/// </remarks>
public sealed class PgnRecord
{
    private readonly ReadOnlyCollection<Move> _mainline;
    private readonly ReadOnlyDictionary<string, string> _headers;
    private ReadOnlyCollection<string?>? _comments;

    internal PgnRecord(
        Position initialPosition,
        Position finalPosition,
        Move[] mainline,
        Dictionary<string, string> headers,
        PgnResult result,
        string?[]? comments)
    {
        InitialPosition = initialPosition;
        FinalPosition = finalPosition;
        _mainline = Array.AsReadOnly(mainline);
        HeaderTable = headers;
        _headers = new ReadOnlyDictionary<string, string>(headers);
        Result = result;
        _comments = comments is null ? null : Array.AsReadOnly(comments);
    }

    /// <summary>Gets the position before the first move in the record.</summary>
    public Position InitialPosition { get; }

    /// <summary>Gets the position after the final move in the record.</summary>
    public Position FinalPosition { get; }

    /// <summary>Gets the record's mainline moves in play order.</summary>
    public IReadOnlyList<Move> Mainline => _mainline;

    /// <summary>Gets the normalized PGN header tags.</summary>
    public IReadOnlyDictionary<string, string> Headers => _headers;

    /// <summary>Gets the result recorded by the PGN.</summary>
    public PgnResult Result { get; }

    /// <summary>
    /// Gets the comment that follows each mainline move: one entry per move in <see cref="Mainline"/>,
    /// <see langword="null"/> where a move has none.
    /// </summary>
    /// <remarks>
    /// Comments are trimmed, and an empty comment counts as none. Two comments after one move are joined
    /// with a single space.
    /// </remarks>
    public IReadOnlyList<string?> Comments => _comments ??= Array.AsReadOnly(new string?[_mainline.Count]);

    /// <summary>
    /// Creates an independent mutable game containing the record's mainline.
    /// </summary>
    /// <returns>A new game at the record's final position.</returns>
    public Game CreateGame()
    {
        var game = new Game(InitialPosition, _mainline.Count);
        foreach (var move in _mainline)
        {
            game.MakeMoveUnchecked(move);
        }

        return game;
    }

    internal Dictionary<string, string> HeaderTable { get; }

    internal string? GetComment(int ply) => _comments?[ply];
}

internal struct PgnCommentBuilder
{
    private string?[]? _comments;

    internal void Add(int ply, ReadOnlySpan<char> text)
    {
        text = text.Trim();
        if (text.IsEmpty)
        {
            return;
        }

        if (_comments is null)
        {
            _comments = new string?[Math.Max(16, ply + 1)];
        }

        while (ply >= _comments.Length)
        {
            Array.Resize(ref _comments, _comments.Length * 2);
        }

        _comments[ply] = _comments[ply] is { } existing
            ? string.Concat(existing, " ", text)
            : text.ToString();
    }

    internal readonly string?[]? ToArray(int plyCount)
    {
        if (_comments is null)
        {
            return null;
        }

        if (_comments.Length == plyCount)
        {
            return _comments;
        }

        var comments = new string?[plyCount];
        Array.Copy(_comments, comments, Math.Min(_comments.Length, plyCount));
        return comments;
    }
}
