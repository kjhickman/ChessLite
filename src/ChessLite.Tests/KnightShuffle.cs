namespace ChessLite.Tests;

internal static class KnightShuffle
{
    internal const string Fen = "4k1n1/8/8/8/8/8/8/1N2K3 w - - 0 1";

    internal static readonly Move[] Cycle =
    [
        Move.CreateQuiet(Square.b1, Square.d2, PieceType.WhiteKnight),
        Move.CreateQuiet(Square.g8, Square.f6, PieceType.BlackKnight),
        Move.CreateQuiet(Square.d2, Square.b1, PieceType.WhiteKnight),
        Move.CreateQuiet(Square.f6, Square.g8, PieceType.BlackKnight),
    ];

    internal static void Play(Game game, int plies)
    {
        for (var ply = 0; ply < plies; ply++)
        {
            game.MakeMoveUnchecked(Cycle[ply % Cycle.Length]);
        }
    }
}
