using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class Chess960FenTests
{
    private const string RookPairs = "rr2k1rr/8/8/8/8/8/8/RR2K1RR w GBgb - 0 1";

    [Test]
    [Arguments("KingNextToTheQueensideRook", "rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1", "h1 a1 h8 a8")]
    [Arguments("KingNextToTheKingsideRook", "1r4kr/pppppppp/8/8/8/8/PPPPPPPP/1R4KR w HBhb - 0 1", "h1 b1 h8 b8")]
    [Arguments("InnerRookWithAnOuterRookBeside", "4k3/8/8/8/8/8/8/4K1RR w G - 0 1", "g1 None None None")]
    [Arguments("OuterRookWithAnInnerRookBeside", "4k3/8/8/8/8/8/8/4K1RR w H - 0 1", "h1 None None None")]
    [Arguments("InnerRooksOnEverySide", RookPairs, "g1 b1 g8 b8")]
    [Arguments("BlackRookBesideAWhiteRook", "Rr1k4/8/8/8/8/8/8/4K3 b b - 0 1", "None None None b8")]
    [Arguments("MidgameRights", "R2rk2b/p2p4/1pp1pr1n/2N2ppp/2P4q/1Q1PPN2/1P1B1PPP/3RKR1B b FDd - 0 16", "f1 d1 None d8")]
    [Arguments("DoubleFischerRandomStart", "rkrnnqbb/pppppppp/8/8/8/8/PPPPPPPP/BBQNNRKR w HFca - 0 1", "h1 f1 c8 a8")]
    public async Task Parse_ShredderCastlingRights_ResolvesEachLetterToTheRookOnItsFile(
        string _,
        string fen,
        string expectedRooks)
    {
        var position = Fen.Parse(fen);

        await Assert.That(CastlingRooks(position)).IsEqualTo(expectedRooks);
    }

    [Test]
    [Arguments("Chess960Start", "nrkrnqbb/pppppppp/8/8/8/8/PPPPPPPP/NRKRNQBB w KQkq - 0 1", "nrkrnqbb/pppppppp/8/8/8/8/PPPPPPPP/NRKRNQBB w DBdb - 0 1")]
    [Arguments("KingNextToTheQueensideRook", "rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w KQkq - 0 1", "rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1")]
    [Arguments("DoubleFischerRandomStart", "rkrnnqbb/pppppppp/8/8/8/8/PPPPPPPP/BBQNNRKR w KQkq - 0 1", "rkrnnqbb/pppppppp/8/8/8/8/PPPPPPPP/BBQNNRKR w HFca - 0 1")]
    [Arguments("XFenMixedWithFileLetters", "rr2k1rr/8/8/8/8/8/8/RR2K1RR w GQkb - 0 1", "rr2k1rr/8/8/8/8/8/8/RR2K1RR w GAhb - 0 1")]
    public async Task Parse_XFenCastlingRights_MatchesTheShredderForm(string _, string xFen, string shredderFen)
    {
        var fromXFen = Fen.Parse(xFen);
        var fromShredderFen = Fen.Parse(shredderFen);

        await Assert.That(CastlingRooks(fromXFen)).IsEqualTo(CastlingRooks(fromShredderFen));
        await Assert.That(fromXFen.ZobristHash).IsEqualTo(fromShredderFen.ZobristHash);
    }

    [Test]
    [Arguments("WhiteKingside", "4k3/8/8/8/8/8/8/4K1RR w K - 0 1", "h1 None None None")]
    [Arguments("WhiteQueenside", "4k3/8/8/8/8/8/8/RR2K3 w Q - 0 1", "None a1 None None")]
    [Arguments("BlackKingside", "4k1rr/8/8/8/8/8/8/4K3 w k - 0 1", "None None h8 None")]
    [Arguments("BlackQueenside", "rr2k3/8/8/8/8/8/8/4K3 w q - 0 1", "None None None a8")]
    [Arguments("EnemyRookInTheCorner", "4k3/8/8/8/8/8/8/4K1Rr w K - 0 1", "g1 None None None")]
    public async Task Parse_XFenLetterWithTwoRooksOnItsSide_ResolvesToTheOuterRookOfItsColor(
        string _,
        string fen,
        string expectedRooks)
    {
        var position = Fen.Parse(fen);

        await Assert.That(CastlingRooks(position)).IsEqualTo(expectedRooks);
    }

    [Test]
    [Arguments("NoRookOnTheNamedFile", "4k3/8/8/8/8/8/8/4K2R w G - 0 1")]
    [Arguments("OnlyAnEnemyRookOnTheNamedFile", "4k3/8/8/8/8/8/8/4K2r w H - 0 1")]
    [Arguments("NoKingsideRookForK", "4k3/8/8/8/8/8/8/R3K3 w K - 0 1")]
    [Arguments("NoQueensideRookForQ", "4k3/8/8/8/8/8/8/4K2R w Q - 0 1")]
    [Arguments("BlackLetterWithNoBlackRook", "4k3/8/8/8/8/8/8/4K2R w h - 0 1")]
    [Arguments("FileLetterWithTheKingOffItsBackRank", "4k3/8/8/8/8/8/4K3/7R w H - 0 1")]
    [Arguments("XFenLetterWithTheKingOffItsBackRank", "4k3/8/8/8/8/8/4K3/7R w K - 0 1")]
    [Arguments("FileLetterOnTheKingsFile", "4k3/8/8/8/8/8/8/4K2R w E - 0 1")]
    public async Task ParseSetup_WhenCastlingLetterNamesNoCastlingRook_ReportsInvalidCastlingRights(string _, string fen)
    {
        var parsed = Fen.TryParseSetup(fen, out var setup);

        await Assert.That(parsed).IsTrue();
        await Assert.That(setup!.Validate()).IsEqualTo(PositionValidationError.InvalidCastlingRights);
    }

    [Test]
    public async Task ParseSetup_FileLetterOnTheKingsFile_CountsAsTheQueensideRight()
    {
        var setup = Fen.ParseSetup("4k3/8/8/8/8/8/8/4K2R w E - 0 1");

        await Assert.That(setup.CastlingRights).IsEqualTo(CastlingRights.WhiteQueenside);
        await Assert.That(setup.WhiteQueensideRook).IsEqualTo(Square.e1);
    }

    [Test]
    [Arguments("Chess960Start", "nrkrnqbb/pppppppp/8/8/8/8/PPPPPPPP/NRKRNQBB w DBdb - 0 1", "KQkq")]
    [Arguments("DoubleFischerRandomStart", "rkrnnqbb/pppppppp/8/8/8/8/PPPPPPPP/BBQNNRKR w HFca - 0 1", "KQkq")]
    [Arguments("OuterRooksOnEverySide", "rr2k1rr/8/8/8/8/8/8/RR2K1RR w HAha - 0 1", "KQkq")]
    [Arguments("InnerRooksOnEverySide", RookPairs, "GBgb")]
    [Arguments("InnerKingsideRook", "4k3/8/8/8/8/8/8/4K1RR w G - 0 1", "G")]
    [Arguments("InnerRookBesideOrthodoxRights", "r3k2r/8/8/8/8/8/8/4K1RR w Gkq - 0 1", "Gkq")]
    [Arguments("BlackInnerQueensideRook", "rr2k3/8/8/8/8/8/8/4K3 b b - 0 1", "b")]
    [Arguments("EnemyRookInTheCorner", "4k3/8/8/8/8/8/8/4K1Rr w G - 0 1", "K")]
    public async Task Format_Chess960Position_WritesXFenCastlingRights(string _, string fen, string expectedRights)
    {
        var written = Fen.Format(Fen.Parse(fen));

        await Assert.That(CastlingField(written)).IsEqualTo(expectedRights);
    }

    [Test]
    [Arguments("OuterRookLeaves", "4k3/8/8/8/8/8/8/4K1RR w G - 0 1", "h1h2", "K")]
    [Arguments("RookArrivesBeyondTheCastlingRook", "4k3/8/8/8/8/8/7R/4K1R1 w K - 0 1", "h2h1", "G")]
    [Arguments("BlackOuterRookLeaves", "rr2k1rr/8/8/8/8/8/8/RR2K1RR b GBgb - 0 1", "h8h7", "GBkb")]
    [Arguments("CastlingRookMoves", RookPairs, "g1g2", "Bgb")]
    [Arguments("CastlingRookCapturesCastlingRook", RookPairs, "b1b8", "Gg")]
    [Arguments("WhiteCastles", RookPairs, "e1c1", "gb")]
    public async Task Format_AfterAMove_WritesCastlingRightsThatParseBackToTheSamePosition(
        string _,
        string fen,
        string move,
        string expectedRights)
    {
        var game = new Game(Fen.Parse(fen));
        game.MakeUciMove(move);

        var written = Fen.Format(game.Position);

        await Assert.That(CastlingField(written)).IsEqualTo(expectedRights);
        await Assert.That(StateOf(Fen.Parse(written))).IsEqualTo(StateOf(game.Position));
    }

    [Test]
    [Arguments("InnerAndOuterRooks", RookPairs)]
    [Arguments("KingLandsOnRookSquare", "r3k1r1/8/8/8/8/8/8/R3K1R1 w GAga - 0 1")]
    [Arguments("InnerKingsideRookWithABishop", "1r2k1r1/8/8/4B3/8/8/8/1R2K1RR w GBgb - 0 1")]
    public async Task Format_EveryPositionToDepthThree_ParsesBackToTheSamePosition(string _, string fen)
    {
        var mismatches = new List<string>();

        var castles = WalkRoundTrips(new Game(Fen.Parse(fen)), depth: 3, mismatches);

        await Assert.That(mismatches).IsEmpty();
        await Assert.That(castles).IsGreaterThan(0);
    }

    private static int WalkRoundTrips(Game game, int depth, List<string> mismatches)
    {
        var written = Fen.Format(game.Position);
        if (StateOf(Fen.Parse(written)) != StateOf(game.Position))
        {
            mismatches.Add(written);
        }
        if (depth == 0)
        {
            return 0;
        }

        Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var castles = 0;
        foreach (var move in moves[..game.WriteLegalMoves(moves)])
        {
            if (move.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle)
            {
                castles++;
            }

            game.MakeMoveUnchecked(move);
            castles += WalkRoundTrips(game, depth - 1, mismatches);
            game.UndoMove();
        }

        return castles;
    }

    private static (ulong Hash, CastlingRights Rights, string Rooks, string Pieces) StateOf(Position position) =>
        (position.ZobristHash, position.CastlingRights, CastlingRooks(position), string.Join(' ', position.EnumeratePieces()));

    private static string CastlingField(string fen) => fen.Split(' ')[2];

    private static string CastlingRooks(Position position) =>
        $"{position.WhiteKingsideRook} {position.WhiteQueensideRook} {position.BlackKingsideRook} {position.BlackQueensideRook}";
}
