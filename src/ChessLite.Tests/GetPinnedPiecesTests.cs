using ChessLite.Parsing;

namespace ChessLite.Tests;

public class GetPinnedPiecesTests
{
    [Test]
    [Arguments("BishopPin", "4k3/8/8/b7/8/8/3N4/4K3 w - - 0 1", "d2")]
    [Arguments("RookPin", "4r1k1/8/8/8/8/8/4B3/4K3 w - - 0 1", "e2")]
    [Arguments("QueenPinsOnDiagonalAndFile", "4k3/8/8/q3q3/8/8/3PN3/4K3 w - - 0 1", "d2 e2")]
    [Arguments("BlackToMove", "4k3/4n3/8/8/8/8/8/4R1K1 b - - 0 1", "e7")]
    [Arguments("PinnedWhileInCheck", "4k3/8/8/b7/8/5n2/3N4/4K3 w - - 0 1", "d2")]
    public async Task GetPinnedPieces_SliderBehindOnePiece_ReturnsThatPiece(string _, string fen, string expected)
    {
        var pinned = Fen.Parse(fen).GetPinnedPieces();

        await Assert.That(pinned).IsEqualTo(Squares(expected));
    }

    [Test]
    [Arguments("StartingPosition", KnownFens.Initial)]
    [Arguments("TwoOwnPiecesBetween", "4k3/4r3/8/8/8/4N3/4B3/4K3 w - - 0 1")]
    [Arguments("OwnAndEnemyPieceBetween", "4k3/4r3/8/8/4p3/8/4B3/4K3 w - - 0 1")]
    [Arguments("EnemyPieceBetween", "4k3/4r3/8/8/4p3/8/8/4K3 w - - 0 1")]
    [Arguments("RookOnDiagonal", "4k3/8/8/r7/8/8/3N4/4K3 w - - 0 1")]
    [Arguments("BishopOnFile", "4b1k1/8/8/8/8/8/4N3/4K3 w - - 0 1")]
    [Arguments("PinOfSideNotToMove", "4k3/8/8/b7/8/8/3N4/4K3 b - - 0 1")]
    [Arguments("EnPassantRankPin", "8/8/8/K1pP3r/8/8/8/7k w - c6 0 2")]
    public async Task GetPinnedPieces_NoAbsolutePin_ReturnsEmpty(string _, string fen)
    {
        var pinned = Fen.Parse(fen).GetPinnedPieces();

        await Assert.That(pinned).IsEqualTo((Bitboard)0);
    }

    [Test]
    [Arguments(KnownFens.Kiwipete, 3)]
    [Arguments(KnownFens.CpwPosition3, 4)]
    [Arguments(KnownFens.CpwPosition4, 3)]
    [Arguments(KnownFens.CpwPosition5, 3)]
    public async Task GetPinnedPieces_EveryPositionInPerftTree_MatchesPiecesWhoseRemovalExposesTheKing(string fen, int depth)
    {
        var game = new Game(Fen.Parse(fen));
        var mismatches = new List<string>();

        var positions = LegalMoveTree.VisitPositions(game, depth, _ =>
        {
            var position = game.Position;
            var expected = PiecesWhoseRemovalExposesTheKing(position);
            var actual = position.GetPinnedPieces();
            if (actual != expected)
            {
                mismatches.Add($"{Fen.Format(position)}: expected {expected}, got {actual}");
            }
        });

        await Assert.That(positions).IsGreaterThan(0);
        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task GetPinnedPieces_AfterWarmup_DoesNotAllocate()
    {
        var position = Fen.Parse("4k3/8/8/q3q3/8/8/3PN3/4K3 w - - 0 1");
        Bitboard pinned = 0;

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1_000, () => pinned = position.GetPinnedPieces());

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(pinned).IsEqualTo(Squares("d2 e2"));
    }

    private static Bitboard PiecesWhoseRemovalExposesTheKing(Position position)
    {
        var us = position.SideToMove;
        var kingSquare = position.KingSquare(us);
        var enemies = position.Occupancy(us.Opponent());
        var attackers = position.GetAttackersTo(kingSquare, position.AllPieces) & enemies;
        var candidates = position.Occupancy(us) & ~Bitboard.Mask(kingSquare);
        Bitboard pinned = 0;
        while (candidates.IsNotEmpty())
        {
            var square = candidates.GetFirstSquare();
            var withoutPiece = position.AllPieces & ~Bitboard.Mask(square);
            if (((position.GetAttackersTo(kingSquare, withoutPiece) & enemies) & ~attackers).IsNotEmpty())
            {
                pinned |= Bitboard.Mask(square);
            }

            candidates &= candidates - 1;
        }

        return pinned;
    }

    private static Bitboard Squares(string squares)
    {
        Bitboard board = 0;
        foreach (var square in squares.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            board |= Bitboard.Mask(Enum.Parse<Square>(square));
        }

        return board;
    }
}
