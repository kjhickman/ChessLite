using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class Chess960GenerationTests
{
    [Test]
    [Arguments("KingStaysLong", "4k3/8/8/8/8/8/8/R1K5 w - - 0 1", "a1", "a1")]
    [Arguments("KingStaysShort", "4k3/8/8/8/8/8/8/6KR w - - 0 1", "h1", "h1")]
    [Arguments("RookStaysShort", "4k3/8/8/8/8/8/8/4KR2 w - - 0 1", "f1", "f1")]
    [Arguments("RookStaysLong", "4k3/8/8/8/8/8/8/3RK3 w - - 0 1", "d1", "d1")]
    [Arguments("SwapShort", "4k3/8/8/8/8/8/8/5KR1 w - - 0 1", "g1", "g1")]
    [Arguments("SwapLong", "4k3/8/8/8/8/8/8/2RK4 w - - 0 1", "c1", "c1")]
    [Arguments("KingLandsOnRookSquare", "4k3/8/8/8/8/8/8/4K1R1 w - - 0 1", "g1", "g1")]
    [Arguments("KingOnB1LongWithRookOnA1", "4k3/8/8/8/8/8/8/RK6 w - - 0 1", "a1", "a1")]
    [Arguments("KingOnB1ShortAcrossTheBoard", "4k3/8/8/8/8/8/8/1K5R w - - 0 1", "h1", "h1")]
    [Arguments("BothWings", "4k3/8/8/8/8/8/8/1R2K1R1 w - - 0 1", "b1 g1", "b1 g1")]
    [Arguments("InnerCastlingRookShort", "4k3/8/8/8/8/8/8/4K1RR w - - 0 1", "g1", "g1")]
    [Arguments("OuterCastlingRookBlockedShort", "4k3/8/8/8/8/8/8/4K1RR w - - 0 1", "h1", "")]
    [Arguments("InnerCastlingRookLong", "4k3/8/8/8/8/8/8/RR2K3 w - - 0 1", "b1", "b1")]
    [Arguments("OuterCastlingRookBlockedLong", "4k3/8/8/8/8/8/8/RR2K3 w - - 0 1", "a1", "")]
    [Arguments("RookBehindLongCastlingRook", "4k3/8/8/8/8/8/8/rR1K4 w - - 0 1", "b1", "")]
    [Arguments("QueenBehindLongCastlingRook", "4k3/8/8/8/8/8/8/qR1K4 w - - 0 1", "b1", "")]
    [Arguments("RookBehindLongCastlingRookKingStays", "4k3/8/8/8/8/8/8/rRK5 w - - 0 1", "b1", "")]
    [Arguments("BishopBehindLongCastlingRook", "4k3/8/8/8/8/8/8/bR1K4 w - - 0 1", "b1", "b1")]
    [Arguments("KnightBehindLongCastlingRook", "4k3/8/8/8/8/8/8/nR1K4 w - - 0 1", "b1", "b1")]
    [Arguments("RookBehindShortCastlingRook", "4k3/8/8/8/8/8/8/4K1Rr w - - 0 1", "g1", "")]
    [Arguments("QueenBehindShortCastlingRook", "4k3/8/8/8/8/8/8/4K1Rq w - - 0 1", "g1", "")]
    [Arguments("RookBehindShortCastlingRookThatStays", "4k3/8/8/8/8/8/8/4KR1r w - - 0 1", "f1", "")]
    [Arguments("InCheck", "4k3/8/8/8/8/8/8/R2rK2R w - - 0 1", "a1 h1", "")]
    [Arguments("AttackedTransitSquare", "r3k2r/8/8/8/8/8/6b1/RK5R w - - 0 1", "a1 h1", "a1")]
    [Arguments("AttackedKingDestination", "2r1k3/8/8/8/8/8/8/R2K4 w - - 0 1", "a1", "")]
    [Arguments("AttackedRookDestinationOnly", "k4r2/8/8/8/8/8/8/6KR w - - 0 1", "h1", "h1")]
    [Arguments("BlockedKingPath", "4k3/8/8/8/8/8/8/1K3N1R w - - 0 1", "h1", "")]
    [Arguments("BlockedRookPathOnly", "4k3/8/8/8/8/8/8/RN1K3R w - - 0 1", "a1 h1", "h1")]
    [Arguments("EnemyPieceOnKingDestination", "4k3/8/8/8/8/8/8/4K1nR w - - 0 1", "h1", "")]
    [Arguments("BlackKingStaysLong", "r1k5/8/8/8/8/8/8/4K3 b - - 0 1", "a8", "a8")]
    [Arguments("BlackRookStaysLong", "3rk3/8/8/8/8/8/8/4K3 b - - 0 1", "d8", "d8")]
    [Arguments("BlackSwapShort", "5kr1/8/8/8/8/8/8/4K3 b - - 0 1", "g8", "g8")]
    [Arguments("BlackKingLandsOnRookSquare", "4k1r1/8/8/8/8/8/8/4K3 b - - 0 1", "g8", "g8")]
    [Arguments("BlackKingOnB8LongWithRookOnA8", "rk6/8/8/8/8/8/8/4K3 b - - 0 1", "a8", "a8")]
    [Arguments("BlackBothWings", "1r2k1r1/8/8/8/8/8/8/4K3 b - - 0 1", "b8 g8", "b8 g8")]
    [Arguments("BlackRookBehindLongCastlingRook", "Rr1k4/8/8/8/8/8/8/4K3 b - - 0 1", "b8", "")]
    [Arguments("BlackQueenBehindLongCastlingRook", "Qr1k4/8/8/8/8/8/8/4K3 b - - 0 1", "b8", "")]
    [Arguments("BlackBishopBehindLongCastlingRook", "Br1k4/8/8/8/8/8/8/4K3 b - - 0 1", "b8", "b8")]
    [Arguments("BlackRookBehindShortCastlingRook", "4k1rR/8/8/8/8/8/8/4K3 b - - 0 1", "g8", "")]
    [Arguments("BlackInCheck", "r2Rk2r/8/8/8/8/8/8/4K3 b - - 0 1", "a8 h8", "")]
    [Arguments("BlackAttackedTransitSquare", "rk5r/6B1/8/8/8/8/8/4K3 b - - 0 1", "a8 h8", "a8")]
    [Arguments("BlackBlockedRookPathOnly", "rn1k3r/8/8/8/8/8/8/4K3 b - - 0 1", "a8 h8", "h8")]
    public async Task GetLegalMoves_Chess960CastlingRights_ContainExactlyTheLegalCastles(
        string _,
        string fen,
        string castlingRooks,
        string rooksThatCanCastle)
    {
        var position = Chess960.BuildPosition(fen, Chess960.Squares(castlingRooks));
        var king = (position.WhiteToMove ? position.WhiteKing : position.BlackKing).GetFirstSquare();
        var expected = Chess960.Squares(rooksThatCanCastle).Select(rook => Move.CreateCastle(king, rook));

        var castles = new Game(position).GetLegalMoves().Where(IsCastle);

        await Assert.That(castles.OrderBy(castle => castle.To)).IsEquivalentTo(expected.OrderBy(castle => castle.To));
    }

    [Test]
    public async Task HasAnyLegalMove_WhenACastleIsTheOnlyLegalMove_ReturnsTrue()
    {
        var game = new Game(Chess960.BuildPosition("k4r2/8/8/8/8/7p/7P/6KR w - - 0 1", Square.h1));

        var legalMoves = game.GetLegalMoves().ToArray();

        await Assert.That(legalMoves).IsEquivalentTo([Move.CreateCastle(Square.g1, Square.h1)]);
        await Assert.That(game.HasAnyLegalMove()).IsTrue();
        await Assert.That(game.GetOutcome()).IsNull();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task GetLegalMoves_EveryBackRankLayoutWithAnEnemyRookOrQueenAndAnOwnKnight_ContainsTheCastleExactlyWhenTheRulesAllowIt(
        bool whiteCastles)
    {
        var mismatches = new List<string>();
        var legalCastles = 0;

        foreach (var layout in BackRankLayout.Every(whiteCastles))
        {
            var expected = layout.RulesAllowTheCastle();
            var generated = new Game(layout.Position).GetLegalMoves().Contains(layout.Castle);
            legalCastles += expected ? 1 : 0;
            if (generated != expected)
            {
                mismatches.Add($"{Fen.Format(layout.Position)} rook {layout.Rook}: generated={generated}, rules={expected}");
            }
        }

        await Assert.That(mismatches).IsEmpty();
        await Assert.That(legalCastles).IsGreaterThan(0);
    }

    private static bool IsCastle(Move move)
    {
        return move.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle;
    }

    private sealed class BackRankLayout
    {
        private const int NoFile = -1;

        private readonly bool _whiteCastles;
        private readonly int _rank;
        private readonly int _kingFile;
        private readonly int _rookFile;

        internal static IEnumerable<BackRankLayout> Every(bool whiteCastles)
        {
            PieceType[] enemyPieces = whiteCastles
                ? [PieceType.BlackRook, PieceType.BlackQueen]
                : [PieceType.WhiteRook, PieceType.WhiteQueen];

            for (var kingFile = 0; kingFile < 8; kingFile++)
            {
                for (var rookFile = 0; rookFile < 8; rookFile++)
                {
                    for (var enemyFile = NoFile; enemyFile < 8; enemyFile++)
                    {
                        for (var knightFile = NoFile; knightFile < 8; knightFile++)
                        {
                            var files = new[] { kingFile, rookFile, enemyFile, knightFile }.Where(file => file != NoFile).ToArray();
                            if (files.Distinct().Count() != files.Length)
                            {
                                continue;
                            }

                            foreach (var enemyPiece in enemyFile == NoFile ? enemyPieces[..1] : enemyPieces)
                            {
                                yield return new BackRankLayout(whiteCastles, kingFile, rookFile, enemyPiece, enemyFile, knightFile);
                            }
                        }
                    }
                }
            }
        }

        private BackRankLayout(bool whiteCastles, int kingFile, int rookFile, PieceType enemyPiece, int enemyFile, int knightFile)
        {
            _whiteCastles = whiteCastles;
            _rank = whiteCastles ? 0 : 7;
            _kingFile = kingFile;
            _rookFile = rookFile;

            var setup = PositionSetup.CreateEmpty();
            setup.WhiteToMove = whiteCastles;
            setup.SetPiece(At(kingFile), whiteCastles ? PieceType.WhiteKing : PieceType.BlackKing);
            setup.SetPiece(At(rookFile), whiteCastles ? PieceType.WhiteRook : PieceType.BlackRook);
            if (enemyFile != NoFile)
            {
                setup.SetPiece(At(enemyFile), enemyPiece);
            }

            if (knightFile != NoFile)
            {
                setup.SetPiece(At(knightFile), whiteCastles ? PieceType.WhiteKnight : PieceType.BlackKnight);
            }

            var otherKing = SquareExtensions.FromRankFile(7 - _rank, rookFile == 0 ? 1 : 0);
            setup.SetPiece(otherKing, whiteCastles ? PieceType.BlackKing : PieceType.WhiteKing);
            switch (whiteCastles, rookFile > kingFile)
            {
                case (true, true):
                    setup.CastlingRights = CastlingRights.WhiteKingside;
                    setup.WhiteKingsideRook = Rook;
                    break;
                case (true, false):
                    setup.CastlingRights = CastlingRights.WhiteQueenside;
                    setup.WhiteQueensideRook = Rook;
                    break;
                case (false, true):
                    setup.CastlingRights = CastlingRights.BlackKingside;
                    setup.BlackKingsideRook = Rook;
                    break;
                case (false, false):
                    setup.CastlingRights = CastlingRights.BlackQueenside;
                    setup.BlackQueensideRook = Rook;
                    break;
            }

            Position = setup.Build();
            Castle = Move.CreateCastle(At(kingFile), Rook);
        }

        internal Position Position { get; }

        internal Move Castle { get; }

        internal Square Rook => At(_rookFile);

        internal bool RulesAllowTheCastle()
        {
            var isShort = _rookFile > _kingFile;
            var kingTo = isShort ? 6 : 2;
            var rookTo = isShort ? 5 : 3;
            for (var file = 0; file < 8; file++)
            {
                var kingPasses = IsBetween(file, _kingFile, kingTo);
                var rookPasses = IsBetween(file, _rookFile, rookTo);
                var holdsAnotherPiece = file != _kingFile && file != _rookFile && Position.PieceAt(At(file)) != PieceType.None;
                if ((kingPasses || rookPasses) && holdsAnotherPiece)
                {
                    return false;
                }

                if (kingPasses && AttackGeneration.IsSquareAttacked(Position, At(file), byWhite: !_whiteCastles))
                {
                    return false;
                }
            }

            var game = new Game(Position, historyCapacity: 1);
            game.MakeMoveUnchecked(Castle);
            return !AttackGeneration.IsSquareAttacked(game.Position, At(kingTo), byWhite: !_whiteCastles);
        }

        private Square At(int file) => SquareExtensions.FromRankFile(_rank, file);

        private static bool IsBetween(int file, int from, int to) => file >= Math.Min(from, to) && file <= Math.Max(from, to);
    }
}
