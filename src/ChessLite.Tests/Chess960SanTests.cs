using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class Chess960SanTests
{
    [Test]
    [Arguments("4k3/8/8/8/8/8/8/RK6 w - - 0 1", Square.a1, "Kc1", "4k3/8/8/8/8/8/8/R1K5 b - - 1 1")]
    [Arguments("4k3/8/8/8/8/8/8/RK6 w - - 0 1", Square.a1, "O-O-O", "4k3/8/8/8/8/8/8/2KR4 b - - 1 1")]
    [Arguments("4k3/8/8/8/8/8/8/R2K4 w - - 0 1", Square.a1, "Kc1", "4k3/8/8/8/8/8/8/R1K5 b - - 1 1")]
    [Arguments("4k3/8/8/8/8/8/8/R2K4 w - - 0 1", Square.a1, "O-O-O", "4k3/8/8/8/8/8/8/2KR4 b - - 1 1")]
    [Arguments("4k3/8/8/8/8/8/8/5K1R w - - 0 1", Square.h1, "Kg1", "4k3/8/8/8/8/8/8/6KR b - - 1 1")]
    [Arguments("4k3/8/8/8/8/8/8/5K1R w - - 0 1", Square.h1, "O-O", "4k3/8/8/8/8/8/8/5RK1 b - - 1 1")]
    [Arguments("rk6/8/8/8/8/8/8/4K3 b - - 0 1", Square.a8, "Kc8", "r1k5/8/8/8/8/8/8/4K3 w - - 1 2")]
    [Arguments("rk6/8/8/8/8/8/8/4K3 b - - 0 1", Square.a8, "O-O-O", "2kr4/8/8/8/8/8/8/4K3 w - - 1 2")]
    public async Task MakeSanMove_KingStepAndCastleThatShareTheirSquares_PlaysTheOneTheSanNames(
        string fen,
        Square rook,
        string san,
        string expectedFen)
    {
        var game = new Game(Chess960.BuildPosition(fen, rook));

        game.MakeSanMove(san);

        await Assert.That(Fen.Format(game.Position)).IsEqualTo(expectedFen);
    }

    [Test]
    [Arguments("4k3/8/8/8/8/8/8/RK6 w - - 0 1", Square.a1, Square.b1, Square.c1, PieceType.WhiteKing, "Kc1", "O-O-O")]
    [Arguments("4k3/8/8/8/8/8/8/R2K4 w - - 0 1", Square.a1, Square.d1, Square.c1, PieceType.WhiteKing, "Kc1", "O-O-O")]
    [Arguments("4k3/8/8/8/8/8/8/5K1R w - - 0 1", Square.h1, Square.f1, Square.g1, PieceType.WhiteKing, "Kg1", "O-O")]
    [Arguments("rk6/8/8/8/8/8/8/4K3 b - - 0 1", Square.a8, Square.b8, Square.c8, PieceType.BlackKing, "Kc8", "O-O-O")]
    public async Task Format_KingStepAndCastleThatShareTheirSquares_WritesEachWithoutDisambiguation(
        string fen,
        Square rook,
        Square from,
        Square to,
        PieceType king,
        string expectedKingStep,
        string expectedCastle)
    {
        var position = Chess960.BuildPosition(fen, rook);

        var kingStep = San.Format(position, Move.CreateQuiet(from, to, king));
        var castle = San.Format(position, Move.CreateCastle(from, rook));

        await Assert.That(kingStep).IsEqualTo(expectedKingStep);
        await Assert.That(castle).IsEqualTo(expectedCastle);
    }

    [Test]
    [Arguments("rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w - - 0 1", "a1 h1 a8 h8")]
    [Arguments("rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R b - - 0 1", "a1 h1 a8 h8")]
    [Arguments("r3k1r1/pppppppp/8/8/8/8/PPPPPPPP/R3K1R1 w - - 0 1", "a1 g1 a8 g8")]
    [Arguments("1r4kr/pppppppp/8/8/8/8/PPPPPPPP/1R4KR b - - 0 1", "b1 h1 b8 h8")]
    [Arguments("r1k4r/pppppppp/8/8/8/8/PPPPPPPP/R1K4R w - - 0 1", "a1 h1 a8 h8")]
    [Arguments("r3kr2/pppppppp/8/8/8/8/PPPPPPPP/R3KR2 w - - 0 1", "a1 f1 a8 f8")]
    [Arguments("3rk2r/pppppppp/8/8/8/8/PPPPPPPP/3RK2R b - - 0 1", "d1 h1 d8 h8")]
    [Arguments("r4kr1/pppppppp/8/8/8/8/PPPPPPPP/R4KR1 w - - 0 1", "a1 g1 a8 g8")]
    [Arguments("2rk3r/pppppppp/8/8/8/8/PPPPPPPP/2RK3R b - - 0 1", "c1 h1 c8 h8")]
    public async Task MakeSanMove_SanOfEveryLegalMoveInChess960Position_PlaysThatMove(string fen, string castlingRooks)
    {
        var position = Chess960.BuildPosition(fen, Chess960.Squares(castlingRooks));
        var legalMoves = new Game(position).GetLegalMoves().ToArray();
        var mismatches = new List<string>();

        foreach (var move in legalMoves)
        {
            var san = San.Format(position, move);
            var game = new Game(position);
            game.MakeSanMove(san);
            var played = game.GetMoveHistory().Single();
            if (played != move)
            {
                mismatches.Add($"{san}: {move.From}{move.To} {move.SpecialMoveType} played as {played.From}{played.To} {played.SpecialMoveType}");
            }
        }

        await Assert.That(legalMoves).Contains(move => move.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle);
        await Assert.That(mismatches).IsEmpty();
    }
}
