using ChessLite.Parsing;

namespace ChessLite.Benchmarks;

internal static class SamplePgn
{
    internal static readonly KeyValuePair<string, string>[] SevenTagRoster =
    [
        new("Event", "Bench"),
        new("Site", "?"),
        new("Date", "2026.01.01"),
        new("Round", "1"),
        new("White", "Engine A"),
        new("Black", "Engine B"),
    ];

    private const string ShortEngineComment = "+0.35/18 1.2s";

    private const string LongEngineComment =
        "+0.35/18 1.2s e4 e5 Nf3 Nc6 Bb5 a6 Ba4 Nf6 O-O Be7 Re1 b5 Bb3 d6 c3 O-O h3 Nb8 d4 Nbd7 Nbd2 Bb7 Bc2 Re8 Nf1 Bf8 Ng3 g6";

    internal static string?[] EngineComments(int plyCount) =>
        [.. Enumerable.Range(0, plyCount).Select(ply => ply % 8 == 0 ? LongEngineComment : ShortEngineComment)];

    internal static Game LongGameAfter(int plyCount) => Play(new Game(), 0, plyCount);

    internal static Game LongGameFrom(int startPly, int plyCount) =>
        Play(new Game(LongGameAfter(startPly).Position), startPly, plyCount);

    internal static string Format(Game game, IReadOnlyList<string?>? comments = null) =>
        Pgn.Format(Pgn.FromGame(game, headers: SevenTagRoster, comments: comments));

    private static Game Play(Game game, int startPly, int plyCount)
    {
        foreach (var move in SampleGames.LongGame.AsSpan(startPly, plyCount))
        {
            game.MakeUciMove(move);
        }

        return game;
    }
}
