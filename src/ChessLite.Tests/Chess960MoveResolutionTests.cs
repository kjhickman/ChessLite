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
    [Arguments("KingLandsOnItsCastlingRook", "4k3/8/8/8/8/8/8/4K1R1 w - - 0 1", Square.g1, Square.e1, Square.g1)]
    [Arguments("KingPassesARookThatStays", "4k3/8/8/8/8/8/8/4KR2 w - - 0 1", Square.f1, Square.e1, Square.g1)]
    [Arguments("KingCrossesItsCastlingRook", "4k3/8/8/8/8/8/8/3RK3 w - - 0 1", Square.d1, Square.e1, Square.c1)]
    [Arguments("KingCrossesTheBoard", "4k3/8/8/8/8/8/8/1K5R w - - 0 1", Square.h1, Square.b1, Square.g1)]
    [Arguments("BlackKingLandsOnItsCastlingRook", "4k1r1/8/8/8/8/8/8/4K3 b - - 0 1", Square.g8, Square.e8, Square.g8)]
    [Arguments("BlackKingCrossesTheBoard", "r6k/8/8/8/8/8/8/4K3 b - - 0 1", Square.a8, Square.h8, Square.c8)]
    public async Task TryGetLegalMove_KingMoveOfTwoOrMoreFilesToItsCastleSquare_ReturnsTheCastle(
        string _,
        string fen,
        Square rook,
        Square from,
        Square to)
    {
        var game = new Game(Chess960.BuildPosition(fen, rook));

        var found = game.TryGetLegalMove(from, to, PromotedPieceType.None, out var move);

        await Assert.That(found).IsTrue();
        await Assert.That(move).IsEqualTo(Move.CreateCastle(from, rook));
    }

    [Test]
    [Arguments("KingOnB1WithRookOnA1", "4k3/8/8/8/8/8/8/RK6 w - - 0 1", Square.a1, Square.b1, Square.c1, PieceType.WhiteKing)]
    [Arguments("KingOnF1WithRookOnH1", "4k3/8/8/8/8/8/8/5K1R w - - 0 1", Square.h1, Square.f1, Square.g1, PieceType.WhiteKing)]
    [Arguments("KingOnD1WithRookOnA1", "4k3/8/8/8/8/8/8/R2K4 w - - 0 1", Square.a1, Square.d1, Square.c1, PieceType.WhiteKing)]
    [Arguments("BlackKingOnB8WithRookOnA8", "rk6/8/8/8/8/8/8/4K3 b - - 0 1", Square.a8, Square.b8, Square.c8, PieceType.BlackKing)]
    public async Task TryGetLegalMove_KingStepThatSharesItsSquaresWithACastle_ReturnsTheKingStep(
        string _,
        string fen,
        Square rook,
        Square from,
        Square to,
        PieceType king)
    {
        var game = new Game(Chess960.BuildPosition(fen, rook));

        var found = game.TryGetLegalMove(from, to, PromotedPieceType.None, out var move);

        await Assert.That(game.GetLegalMoves()).Contains(Move.CreateCastle(from, rook));
        await Assert.That(found).IsTrue();
        await Assert.That(move).IsEqualTo(Move.CreateQuiet(from, to, king));
    }

    [Test]
    [Arguments("SwapShort", "4k3/8/8/8/8/8/8/5KR1 w - - 0 1", Square.g1, Square.f1, Square.g1)]
    [Arguments("SwapLong", "4k3/8/8/8/8/8/8/2RK4 w - - 0 1", Square.c1, Square.d1, Square.c1)]
    [Arguments("KingStaysLong", "4k3/8/8/8/8/8/8/R1K5 w - - 0 1", Square.a1, Square.c1, Square.c1)]
    [Arguments("KingStaysShort", "4k3/8/8/8/8/8/8/6KR w - - 0 1", Square.h1, Square.g1, Square.g1)]
    [Arguments("BlackSwapShort", "5kr1/8/8/8/8/8/8/4K3 b - - 0 1", Square.g8, Square.f8, Square.g8)]
    public async Task TryGetLegalMove_SquaresOfACastleWhoseKingMovesFewerThanTwoFilesWithNoKingStep_ReturnsFalse(
        string _,
        string fen,
        Square rook,
        Square from,
        Square to)
    {
        var game = new Game(Chess960.BuildPosition(fen, rook));

        var found = game.TryGetLegalMove(from, to, PromotedPieceType.None, out var move);

        await Assert.That(game.GetLegalMoves()).Contains(Move.CreateCastle(from, rook));
        await Assert.That(found).IsFalse();
        await Assert.That(move).IsEqualTo(Move.NullMove);
    }

    [Test]
    [Arguments("RookThatDoesNotCastle", "4k3/8/8/8/8/8/8/4K1RR w - - 0 1", "h1")]
    [Arguments("RookWithoutTheRight", "4k3/8/8/8/8/8/8/4K1R1 w - - 0 1", "")]
    [Arguments("ShieldedCastle", "4k3/8/8/8/8/8/8/rR3K2 w - - 0 1", "b1")]
    public async Task TryGetLegalMove_KingMoveOfTwoFilesWithoutALegalCastle_ReturnsFalse(string _, string fen, string castlingRooks)
    {
        var position = Chess960.BuildPosition(fen, Chess960.Squares(castlingRooks));
        var game = new Game(position);
        var king = position.WhiteKing.GetFirstSquare();
        var destination = king > Square.e1 ? Square.c1 : Square.g1;

        var found = game.TryGetLegalMove(king, destination, PromotedPieceType.None, out var move);

        await Assert.That(found).IsFalse();
        await Assert.That(move).IsEqualTo(Move.NullMove);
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
    [Arguments("4k3/8/8/8/8/8/8/rR1K4 w - - 0 1", "b1")]
    [Arguments("4k3/8/8/8/8/8/8/4K1RR w - - 0 1", "g1")]
    public async Task TryGetLegalMove_EveryCandidateInChess960Position_MatchesTheLegalMoveItsSquaresName(string fen, string castlingRooks)
    {
        var game = new Game(Chess960.BuildPosition(fen, Chess960.Squares(castlingRooks)));
        var legalMoves = game.GetLegalMoves().ToArray();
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
                    var found = game.TryGetLegalMove(from, to, promotion, out var move);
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
    [Arguments("KingStaysLong", "4k3/8/8/8/8/8/8/R1K5 w - - 0 1", Square.a1, "4k3/8/8/8/8/8/8/2KR4 b - - 1 1")]
    [Arguments("KingStaysShort", "4k3/8/8/8/8/8/8/6KR w - - 0 1", Square.h1, "4k3/8/8/8/8/8/8/5RK1 b - - 1 1")]
    [Arguments("SwapShort", "4k3/8/8/8/8/8/8/5KR1 w - - 0 1", Square.g1, "4k3/8/8/8/8/8/8/5RK1 b - - 1 1")]
    [Arguments("SwapLong", "4k3/8/8/8/8/8/8/2RK4 w - - 0 1", Square.c1, "4k3/8/8/8/8/8/8/2KR4 b - - 1 1")]
    [Arguments("KingOnB1WithRookOnA1", "4k3/8/8/8/8/8/8/RK6 w - - 0 1", Square.a1, "4k3/8/8/8/8/8/8/2KR4 b - - 1 1")]
    [Arguments("KingOnF1WithRookOnH1", "4k3/8/8/8/8/8/8/5K1R w - - 0 1", Square.h1, "4k3/8/8/8/8/8/8/5RK1 b - - 1 1")]
    [Arguments("KingLandsOnItsCastlingRook", "4k3/8/8/8/8/8/8/4K1R1 w - - 0 1", Square.g1, "4k3/8/8/8/8/8/8/5RK1 b - - 1 1")]
    [Arguments("BlackKingStaysLong", "r1k5/8/8/8/8/8/8/4K3 b - - 0 1", Square.a8, "2kr4/8/8/8/8/8/8/4K3 w - - 1 2")]
    [Arguments("BlackKingOnB8WithRookOnA8", "rk6/8/8/8/8/8/8/4K3 b - - 0 1", Square.a8, "2kr4/8/8/8/8/8/8/4K3 w - - 1 2")]
    public async Task TryMakeMove_GeneratedChess960Castle_PlaysTheCastle(string _, string fen, Square rook, string expectedFen)
    {
        var game = new Game(Chess960.BuildPosition(fen, rook));
        var castle = game.GetLegalMoves().Single(IsCastle);

        var made = game.TryMakeMove(castle);

        await Assert.That(made).IsTrue();
        await Assert.That(Fen.Format(game.Position)).IsEqualTo(expectedFen);
        await Assert.That(game.GetMoveHistory()).IsEquivalentTo([castle]);
    }

    [Test]
    public async Task TryMakeMove_KingStepThatSharesItsSquaresWithACastle_PlaysTheKingStep()
    {
        var game = new Game(Chess960.BuildPosition("4k3/8/8/8/8/8/8/RK6 w - - 0 1", Square.a1));
        var kingStep = Move.CreateQuiet(Square.b1, Square.c1, PieceType.WhiteKing);

        var made = game.TryMakeMove(kingStep, out var delta);

        await Assert.That(made).IsTrue();
        await Assert.That(Fen.Format(game.Position)).IsEqualTo("4k3/8/8/8/8/8/8/R1K5 b - - 1 1");
        await Assert.That(delta.Removed.Count).IsEqualTo(1);
        await Assert.That(game.GetMoveHistory()).IsEquivalentTo([kingStep]);
    }

    [Test]
    public async Task MakeMove_PublicShortCastleWhenTheCastlingRookIsOffTheHFile_PlaysTheLegalCastle()
    {
        var game = new Game(Chess960.BuildPosition("4k3/8/8/8/8/8/8/4K1R1 w - - 0 1", Square.g1));

        game.MakeMove(Move.CreateShortCastle(isWhite: true));

        await Assert.That(Fen.Format(game.Position)).IsEqualTo("4k3/8/8/8/8/8/8/5RK1 b - - 1 1");
        await Assert.That(game.GetMoveHistory()).IsEquivalentTo([Move.CreateCastle(Square.e1, Square.g1)]);
    }

    [Test]
    [Arguments("ShieldedCastle", "4k3/8/8/8/8/8/8/rR1K4 w - - 0 1", Square.b1, Square.d1, Square.b1)]
    [Arguments("BlockedCastle", "4k3/8/8/8/8/8/8/RN1K4 w - - 0 1", Square.a1, Square.d1, Square.a1)]
    [Arguments("CastleWithoutItsRight", "4k3/8/8/8/8/8/8/RK5R w - - 0 1", Square.a1, Square.b1, Square.h1)]
    public async Task MakeMove_Chess960CastleThatIsNotLegal_ThrowsAndLeavesGameUnchanged(
        string _,
        string fen,
        Square castlingRook,
        Square king,
        Square rook)
    {
        var game = new Game(Chess960.BuildPosition(fen, castlingRook));
        var before = Fen.Format(game.Position);

        var exception = Assert.Throws<ArgumentException>(() => game.MakeMove(Move.CreateCastle(king, rook)));

        await Assert.That(exception).IsNotNull();
        await Assert.That(Fen.Format(game.Position)).IsEqualTo(before);
        await Assert.That(game.GetMoveHistory()).IsEmpty();
    }

    private static bool IsCastle(Move move)
    {
        return move.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle;
    }
}
