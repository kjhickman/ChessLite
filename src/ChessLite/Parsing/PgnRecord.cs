using System.Collections.ObjectModel;
using ChessLite.Movement;
using ChessLite.State;

namespace ChessLite.Parsing;

/// <summary>
/// Represents an immutable mainline PGN game record.
/// </summary>
/// <remarks>Comments, numeric annotation glyphs, and variations are not retained.</remarks>
public sealed class PgnRecord
{
    private readonly ReadOnlyCollection<Move> _mainline;
    private readonly ReadOnlyDictionary<string, string> _headers;

    internal PgnRecord(
        Position initialPosition,
        Position finalPosition,
        Move[] mainline,
        Dictionary<string, string> headers,
        PgnResult result)
    {
        InitialPosition = initialPosition;
        FinalPosition = finalPosition;
        _mainline = Array.AsReadOnly(mainline);
        _headers = new ReadOnlyDictionary<string, string>(headers);
        Result = result;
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
}
