using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;
using static ChessLite.Primitives.Square;

namespace ChessLite.Tests;

public class AttackQueryTests
{
    private const string BothColorsAttackD4 = "7k/3q4/1b6/4pn2/3P4/1NP1K3/8/3R4 w - - 0 1";

    [Test]
    [Arguments(true, c5, e5)]
    [Arguments(false, c3, e3)]
    public async Task GetPawnAttacks_FromCenter_ReturnsForwardDiagonals(bool isWhite, Square left, Square right)
    {
        await Assert.That(Attacks.GetPawnAttacks(d4, isWhite ? PlayerColor.White : PlayerColor.Black)).IsEqualTo(Mask(left, right));
    }

    [Test]
    [Arguments(a4, true, b5)]
    [Arguments(h4, true, g5)]
    [Arguments(a4, false, b3)]
    [Arguments(h4, false, g3)]
    [Arguments(a1, true, b2)]
    [Arguments(h8, false, g7)]
    public async Task GetPawnAttacks_FromEdge_DoesNotWrap(Square square, bool isWhite, Square expected)
    {
        await Assert.That(Attacks.GetPawnAttacks(square, isWhite ? PlayerColor.White : PlayerColor.Black)).IsEqualTo(expected.ToMask());
    }

    [Test]
    [Arguments(d8, true)]
    [Arguments(d1, false)]
    public async Task GetPawnAttacks_FromPromotionRank_ReturnsEmpty(Square square, bool isWhite)
    {
        await Assert.That(Attacks.GetPawnAttacks(square, isWhite ? PlayerColor.White : PlayerColor.Black).IsEmpty()).IsTrue();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task GetPawnAttacks_WithoutPawns_ReturnsEmpty(bool isWhite)
    {
        Bitboard pawns = 0;

        await Assert.That(Attacks.GetPawnAttacks(pawns, isWhite ? PlayerColor.White : PlayerColor.Black).IsEmpty()).IsTrue();
    }

    [Test]
    [Arguments(true, 1, 2)]
    [Arguments(false, 6, 5)]
    public async Task GetPawnAttacks_FromFullStartingRank_AttacksEntireNextRank(bool isWhite, int startingRank, int attackedRank)
    {
        await Assert.That(Attacks.GetPawnAttacks(Bitboard.GetRankMask(startingRank), isWhite ? PlayerColor.White : PlayerColor.Black))
            .IsEqualTo(Bitboard.GetRankMask(attackedRank));
    }

    [Test]
    public async Task GetPawnAttacks_FromMultipleFiles_ReturnsCombinedAttacksWithoutWrapping()
    {
        await Assert.That(Attacks.GetPawnAttacks(Mask(a2, c2, h4, a8), PlayerColor.White)).IsEqualTo(Mask(b3, d3, g5));
        await Assert.That(Attacks.GetPawnAttacks(Mask(h7, f7, a4, h1), PlayerColor.Black)).IsEqualTo(Mask(e6, g6, b3));
    }

    [Test]
    [Arguments(true, 7)]
    [Arguments(false, 0)]
    public async Task GetPawnAttacks_WithOnlyPromotionRankPawns_ReturnsEmpty(bool isWhite, int rank)
    {
        await Assert.That(Attacks.GetPawnAttacks(Bitboard.GetRankMask(rank), isWhite ? PlayerColor.White : PlayerColor.Black).IsEmpty()).IsTrue();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task GetPawnAttacks_WithVariedPawnSets_MatchesUnionOfSinglePawnAttacks(bool isWhite)
    {
        Bitboard[] pawnSets =
        [
            Mask(a1, h1, a8, h8),
            Mask(a3, b4, c3, d5, e6, f5, g4, h6),
            Bitboard.GetRankMask(1) | Bitboard.GetRankMask(6),
            0x55AA55AA55AA55AAUL,
            ulong.MaxValue,
        ];

        foreach (var pawns in pawnSets)
        {
            Bitboard expected = 0;
            for (var i = 0; i < 64; i++)
            {
                var square = (Square)i;
                if (pawns.Intersects(square))
                {
                    expected |= Attacks.GetPawnAttacks(square, isWhite ? PlayerColor.White : PlayerColor.Black);
                }
            }

            await Assert.That(Attacks.GetPawnAttacks(pawns, isWhite ? PlayerColor.White : PlayerColor.Black)).IsEqualTo(expected);
        }
    }

    [Test]
    public async Task GetKnightAttacks_FromCenterAndEdges_ReturnsOnlyOnBoardJumps()
    {
        await Assert.That(Attacks.GetKnightAttacks(d4)).IsEqualTo(Mask(b3, b5, c2, c6, e2, e6, f3, f5));
        await Assert.That(Attacks.GetKnightAttacks(a4)).IsEqualTo(Mask(b2, b6, c3, c5));
        await Assert.That(Attacks.GetKnightAttacks(h4)).IsEqualTo(Mask(g2, g6, f3, f5));
        await Assert.That(Attacks.GetKnightAttacks(a1)).IsEqualTo(Mask(b3, c2));
    }

    [Test]
    public async Task GetKingAttacks_FromCenterAndCorner_ReturnsOnlyAdjacentSquares()
    {
        await Assert.That(Attacks.GetKingAttacks(d4)).IsEqualTo(Mask(c3, c4, c5, d3, d5, e3, e4, e5));
        await Assert.That(Attacks.GetKingAttacks(h8)).IsEqualTo(Mask(g7, g8, h7));
    }

    [Test]
    public async Task GetSliderAttacks_OnEmptyBoard_ReturnFullRays()
    {
        var diagonals = Mask(e5, f6, g7, h8, c5, b6, a7, e3, f2, g1, c3, b2, a1);
        var ranksAndFiles = Mask(d5, d6, d7, d8, d3, d2, d1, e4, f4, g4, h4, c4, b4, a4);

        await Assert.That(Attacks.GetBishopAttacks(d4, 0)).IsEqualTo(diagonals);
        await Assert.That(Attacks.GetRookAttacks(d4, 0)).IsEqualTo(ranksAndFiles);
        await Assert.That(Attacks.GetQueenAttacks(d4, 0)).IsEqualTo(diagonals | ranksAndFiles);
    }

    [Test]
    public async Task GetSliderAttacks_WithPieces_IncludeFirstBlockerOfEitherColorButNotOrigin()
    {
        var position = Fen.Parse("7k/P7/3P4/4P3/p2Q1p2/8/1p6/6K1 w - - 0 1");
        var diagonals = Mask(e5, c5, b6, a7, e3, f2, g1, c3, b2);
        var ranksAndFiles = Mask(d5, d6, d3, d2, d1, e4, f4, c4, b4, a4);

        await Assert.That(Attacks.GetBishopAttacks(d4, position.AllPieces)).IsEqualTo(diagonals);
        await Assert.That(Attacks.GetRookAttacks(d4, position.AllPieces)).IsEqualTo(ranksAndFiles);
        await Assert.That(Attacks.GetQueenAttacks(d4, position.AllPieces)).IsEqualTo(diagonals | ranksAndFiles);
    }

    [Test]
    public async Task GetSliderAttacks_FromCorner_IncludeFarEdgeBlockers()
    {
        var occupancy = Mask(a1, a8, h1, h8);
        var diagonals = Mask(b2, c3, d4, e5, f6, g7, h8);
        var ranksAndFiles = Mask(a2, a3, a4, a5, a6, a7, a8, b1, c1, d1, e1, f1, g1, h1);

        await Assert.That(Attacks.GetBishopAttacks(a1, occupancy)).IsEqualTo(diagonals);
        await Assert.That(Attacks.GetRookAttacks(a1, occupancy)).IsEqualTo(ranksAndFiles);
        await Assert.That(Attacks.GetQueenAttacks(a1, occupancy)).IsEqualTo(diagonals | ranksAndFiles);
    }

    [Test]
    [Arguments(None)]
    [Arguments((Square)(-2))]
    [Arguments((Square)64)]
    public async Task GetPieceAttacks_WithInvalidSquare_ThrowArgumentOutOfRangeException(Square square)
    {
        await Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => Attacks.GetPawnAttacks(square, PlayerColor.White))?.ParamName).IsEqualTo(nameof(square));
        await Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => Attacks.GetKnightAttacks(square))?.ParamName).IsEqualTo(nameof(square));
        await Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => Attacks.GetBishopAttacks(square, 0))?.ParamName).IsEqualTo(nameof(square));
        await Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => Attacks.GetRookAttacks(square, 0))?.ParamName).IsEqualTo(nameof(square));
        await Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => Attacks.GetQueenAttacks(square, 0))?.ParamName).IsEqualTo(nameof(square));
        await Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => Attacks.GetKingAttacks(square))?.ParamName).IsEqualTo(nameof(square));
    }

    [Test]
    public async Task GetAttacks_InStartingPosition_ReturnsEachSidesFullAttackMap()
    {
        var position = new Position();
        var white = Mask(b1, c1, d1, e1, f1, g1) | Bitboard.GetRankMask(1) | Bitboard.GetRankMask(2);
        var black = Mask(b8, c8, d8, e8, f8, g8) | Bitboard.GetRankMask(6) | Bitboard.GetRankMask(5);

        await Assert.That(position.GetAttacks(PlayerColor.White)).IsEqualTo(white);
        await Assert.That(position.GetAttacks(PlayerColor.Black)).IsEqualTo(black);
    }

    [Test]
    public async Task GetAttacks_WithPinnedKnight_IncludesItsAttacksAndDefendedFriendlyPieces()
    {
        var position = Fen.Parse("k3r3/8/8/8/8/8/4N3/4K3 w - - 0 1");
        var white = Mask(d1, f1, d2, e2, f2, d4, f4, c3, g3, c1, g1);
        var black = Mask(a7, b7, a8, b8, c8, d8, f8, g8, h8, e7, e6, e5, e4, e3, e2);

        await Assert.That(position.GetAttacks(PlayerColor.White)).IsEqualTo(white);
        await Assert.That(position.GetAttacks(PlayerColor.Black)).IsEqualTo(black);
    }

    [Test]
    public async Task GetAttacks_WhenSliderChecksOpposingKing_StopsAtTheKing()
    {
        var position = Fen.Parse("R7/8/8/k7/8/8/8/7K b - - 0 1");
        var expected = Mask(b8, c8, d8, e8, f8, g8, h8, a7, a6, a5, g1, g2, h2);

        await Assert.That(position.GetAttacks(PlayerColor.White)).IsEqualTo(expected);
    }

    [Test]
    [Arguments("7k/8/8/8/8/2P5/8/K7 w - - 0 1", true)]
    [Arguments("7k/8/8/2p5/8/8/8/K7 w - - 0 1", false)]
    [Arguments("7k/8/8/8/8/1N6/8/K7 w - - 0 1", true)]
    [Arguments("7k/8/8/5n2/8/8/8/K7 w - - 0 1", false)]
    [Arguments("7k/8/8/8/8/8/1B6/K7 w - - 0 1", true)]
    [Arguments("7k/8/5b2/8/8/8/8/K7 w - - 0 1", false)]
    [Arguments("7k/8/8/8/8/8/8/K2R4 w - - 0 1", true)]
    [Arguments("7k/3r4/8/8/8/8/8/K7 w - - 0 1", false)]
    [Arguments("7k/8/8/8/8/8/5Q2/K7 w - - 0 1", true)]
    [Arguments("7k/8/3q4/8/8/8/8/K7 w - - 0 1", false)]
    [Arguments("7k/8/8/8/8/4K3/8/8 w - - 0 1", true)]
    [Arguments("8/8/8/4k3/8/8/8/K7 w - - 0 1", false)]
    public async Task IsSquareAttacked_WithSingleAttacker_DistinguishesTheAttackingColor(string fen, bool byWhite)
    {
        var position = Fen.Parse(fen);

        await Assert.That(position.IsSquareAttacked(d4, byWhite ? PlayerColor.White : PlayerColor.Black)).IsTrue();
        await Assert.That(position.IsSquareAttacked(d4, byWhite ? PlayerColor.Black : PlayerColor.White)).IsFalse();
    }

    [Test]
    public async Task IsSquareAttacked_WithBlockedSliders_IsTrueAtFirstBlockersAndFalseBeyond()
    {
        var position = Fen.Parse("7k/3r4/8/3p4/8/2p5/1B6/K7 w - - 0 1");

        await Assert.That(position.IsSquareAttacked(c3, PlayerColor.White)).IsTrue();
        await Assert.That(position.IsSquareAttacked(d5, PlayerColor.Black)).IsTrue();
        await Assert.That(position.IsSquareAttacked(d4, PlayerColor.White)).IsFalse();
        await Assert.That(position.IsSquareAttacked(d4, PlayerColor.Black)).IsFalse();
    }

    [Test]
    [Arguments(None)]
    [Arguments((Square)(-2))]
    [Arguments((Square)64)]
    public async Task IsSquareAttacked_WithInvalidSquare_ThrowsArgumentOutOfRangeException(Square square)
    {
        var position = new Position();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => position.IsSquareAttacked(square, PlayerColor.White));

        await Assert.That(exception?.ParamName).IsEqualTo(nameof(square));
    }

    [Test]
    public async Task GetAttackersTo_WithBothColorsAttacking_ReturnsAttackerSquaresFilterableByColor()
    {
        var position = Fen.Parse(BothColorsAttackD4);
        var white = Mask(d1, b3, c3, e3);
        var black = Mask(d7, b6, e5, f5);

        var attackers = position.GetAttackersTo(d4, position.AllPieces);

        await Assert.That(attackers).IsEqualTo(white | black);
        await Assert.That(attackers & position.WhitePieces).IsEqualTo(white);
        await Assert.That(attackers & position.BlackPieces).IsEqualTo(black);
    }

    [Test]
    [Arguments("7k/8/8/8/8/2B5/1q6/K7 w - - 0 1", c3, b2)]
    [Arguments("7k/3R4/8/3r4/8/8/8/K7 w - - 0 1", d5, d7)]
    [Arguments("7k/6B1/8/4p3/8/8/8/K7 b - - 0 1", e5, g7)]
    public async Task GetAttackersTo_WhenFrontAttackerIsRemoved_RevealsRearSlider(string fen, Square front, Square rear)
    {
        var position = Fen.Parse(fen);

        await Assert.That(position.GetAttackersTo(d4, position.AllPieces)).IsEqualTo(front.ToMask());
        await Assert.That(position.GetAttackersTo(d4, position.AllPieces.ClearSquare(front))).IsEqualTo(rear.ToMask());
    }

    [Test]
    [Arguments(b3, c3, e3)]
    [Arguments(c3, b3, e3)]
    [Arguments(e3, b3, c3)]
    public async Task GetAttackersTo_WhenLeaperIsRemoved_StillReturnsOtherLeapers(Square removed, Square first, Square second)
    {
        var position = Fen.Parse("7k/8/8/8/8/1NP1K3/8/8 w - - 0 1");

        await Assert.That(position.GetAttackersTo(d4, position.AllPieces)).IsEqualTo(Mask(b3, c3, e3));
        await Assert.That(position.GetAttackersTo(d4, position.AllPieces.ClearSquare(removed))).IsEqualTo(Mask(first, second));
    }

    [Test]
    public async Task GetAttackersTo_WithSyntheticBlocker_StopsRayWithoutAddingAttacker()
    {
        var position = Fen.Parse("7k/3r4/8/8/8/8/8/K7 w - - 0 1");

        await Assert.That(position.GetAttackersTo(d4, position.AllPieces)).IsEqualTo(d7.ToMask());
        await Assert.That(position.GetAttackersTo(d4, position.AllPieces.SetSquare(d5)).IsEmpty()).IsTrue();
    }

    [Test]
    public async Task GetAttackersTo_WithZeroOccupancy_ReturnsEmpty()
    {
        var position = Fen.Parse(BothColorsAttackD4);

        await Assert.That(position.GetAttackersTo(d4, 0).IsEmpty()).IsTrue();
    }

    [Test]
    public async Task GetAttackersTo_WhenTargetBitChanges_ReturnsTheSameAttackers()
    {
        var position = Fen.Parse(BothColorsAttackD4);
        var attackers = position.GetAttackersTo(d4, position.AllPieces);

        await Assert.That(position.GetAttackersTo(d4, position.AllPieces.ClearSquare(d4))).IsEqualTo(attackers);
    }

    [Test]
    [Arguments(None)]
    [Arguments((Square)(-2))]
    [Arguments((Square)64)]
    public async Task GetAttackersTo_WithInvalidSquare_ThrowsArgumentOutOfRangeException(Square square)
    {
        var position = new Position();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => position.GetAttackersTo(square, position.AllPieces));

        await Assert.That(exception?.ParamName).IsEqualTo(nameof(square));
    }

    [Test]
    public async Task AttackQueries_AfterWarmup_DoesNotAllocate()
    {
        var position = new Position();
        Bitboard result = 0;

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1, () => result = QueryAllAttacks(position));

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(result.IsNotEmpty()).IsTrue();
    }

    private static Bitboard QueryAllAttacks(Position position)
    {
        var occupancy = position.AllPieces;
        Bitboard attacks = 0;
        for (var i = 0; i < 1_000; i++)
        {
            var square = (Square)(i % 64);
            var isWhite = (i / 64) % 2 == 0;
            attacks |= Attacks.GetPawnAttacks(square, isWhite ? PlayerColor.White : PlayerColor.Black)
                | Attacks.GetPawnAttacks(position.WhitePawns, isWhite ? PlayerColor.White : PlayerColor.Black)
                | Attacks.GetKnightAttacks(square)
                | Attacks.GetBishopAttacks(square, occupancy)
                | Attacks.GetRookAttacks(square, occupancy)
                | Attacks.GetQueenAttacks(square, occupancy)
                | Attacks.GetKingAttacks(square)
                | position.GetAttacks(isWhite ? PlayerColor.White : PlayerColor.Black)
                | position.GetAttackersTo(square, occupancy);
            if (position.IsSquareAttacked(square, isWhite ? PlayerColor.White : PlayerColor.Black))
            {
                attacks |= square.ToMask();
            }
        }

        return attacks;
    }

    private static Bitboard Mask(params ReadOnlySpan<Square> squares)
    {
        Bitboard mask = 0;
        foreach (var square in squares)
        {
            mask |= square.ToMask();
        }

        return mask;
    }
}
