using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class Chess960MoveResolutionTests
{
    private static readonly PromotedPieceType[] PromotionChoices =
    [
        PromotedPieceType.None,
        PromotedPieceType.Knight,
        PromotedPieceType.Bishop,
        PromotedPieceType.Rook,
        PromotedPieceType.Queen,
    ];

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
    [Arguments("4k3/8/8/8/8/8/8/rR1K4 w - - 0 1", "b1")]
    [Arguments("4k3/8/8/8/8/8/8/4K1RR w - - 0 1", "g1")]
    [Arguments("4k3/8/8/8/8/8/8/5K1R w - - 0 1", "h1")]
    [Arguments("4k3/8/8/8/8/8/8/R2K4 w - - 0 1", "a1")]
    public async Task TryGetLegalMove_EveryCandidateInChess960Position_MatchesTheLegalMoveItsSquaresName(string fen, string castlingRooks)
    {
        var game = new Game(Chess960.BuildPosition(fen, Chess960.Squares(castlingRooks)));
        var legalMoves = game.Position.GetLegalMoves().ToArray();
        var mismatches = new List<string>();

        for (var from = Square.a1; from <= Square.h8; from++)
        {
            for (var to = Square.a1; to <= Square.h8; to++)
            {
                foreach (var promotion in PromotionChoices)
                {
                    var named = legalMoves
                        .Where(move => move.From == from && move.To == to && move.PromotedPieceType == promotion)
                        .Where(move => !IsCastle(move) || Math.Abs(to.GetFile() - from.GetFile()) >= 2)
                        .ToArray();
                    var found = game.Position.TryGetLegalMove(from, to, promotion, out var move);
                    if (named.Length > 1 || found != (named.Length == 1) || move != named.SingleOrDefault())
                    {
                        mismatches.Add($"{from}{to} {promotion}: found={found} {move.SpecialMoveType}, named={named.Length}");
                    }
                }
            }
        }

        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task MakeMove_PublicShortCastleWhenTheCastlingRookIsOffTheHFile_PlaysTheLegalCastle()
    {
        var game = new Game(Chess960.BuildPosition("4k3/8/8/8/8/8/8/4K1R1 w - - 0 1", Square.g1));

        game.MakeMove(Move.CreateShortCastle(PlayerColor.White));

        await Assert.That(Fen.Format(game.Position)).IsEqualTo("4k3/8/8/8/8/8/8/5RK1 b - - 1 1");
        await Assert.That(game.GetMoveHistory()).IsEquivalentTo([Move.CreateCastle(Square.e1, Square.g1)]);
    }

    [Test]
    public async Task MakeMove_Chess960CastleWithARookThatHasNoRight_ThrowsAndLeavesGameUnchanged()
    {
        var game = new Game(Chess960.BuildPosition("4k3/8/8/8/8/8/8/RK5R w - - 0 1", Square.a1));
        var before = Fen.Format(game.Position);

        var exception = Assert.Throws<ArgumentException>(() => game.MakeMove(Move.CreateCastle(Square.b1, Square.h1)));

        await Assert.That(exception).IsNotNull();
        await Assert.That(Fen.Format(game.Position)).IsEqualTo(before);
        await Assert.That(game.GetMoveHistory()).IsEmpty();
    }

    private static bool IsCastle(Move move)
    {
        return move.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle;
    }
}
