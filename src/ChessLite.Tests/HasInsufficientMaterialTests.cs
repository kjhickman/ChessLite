using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class HasInsufficientMaterialTests
{
    private static readonly Square[] WhiteKnightSquares = [Square.b1, Square.g1];
    private static readonly Square[] WhiteLightBishopSquares = [Square.d1, Square.f1];
    private static readonly Square[] WhiteDarkBishopSquares = [Square.c1, Square.a3];
    private static readonly Square[] BlackKnightSquares = [Square.b8, Square.g8];
    private static readonly Square[] BlackLightBishopSquares = [Square.c8, Square.a6];
    private static readonly Square[] BlackDarkBishopSquares = [Square.d8, Square.f8];

    [Test]
    public async Task HasInsufficientMaterial_WhenLoneKingFacesQueen_ReturnsTrueForLoneKing()
    {
        var game = new Game(Fen.Parse("4k3/8/1q6/8/8/8/8/7K w - - 0 1"));

        await Assert.That(game.Position.HasInsufficientMaterial(PlayerColor.White)).IsTrue();
        await Assert.That(game.Position.HasInsufficientMaterial(PlayerColor.Black)).IsFalse();
    }

    [Test]
    public async Task HasInsufficientMaterial_WhenKnightFacesLoneKing_ReturnsTrue()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/8/8/8/4KN2 w - - 0 1"));

        await Assert.That(game.Position.HasInsufficientMaterial(PlayerColor.White)).IsTrue();
    }

    [Test]
    public async Task HasInsufficientMaterial_WhenKnightFacesRook_ReturnsFalse()
    {
        var game = new Game(Fen.Parse("4k1n1/8/8/8/8/8/8/R3K3 w - - 0 1"));

        await Assert.That(game.Position.HasInsufficientMaterial(PlayerColor.Black)).IsFalse();
    }

    [Test]
    public async Task HasInsufficientMaterial_WhenBishopFacesSameColorBishop_ReturnsTrue()
    {
        var game = new Game(Fen.Parse("2b1k3/8/8/8/8/8/8/4KB2 w - - 0 1"));

        await Assert.That(game.Position.HasInsufficientMaterial(PlayerColor.White)).IsTrue();
        await Assert.That(game.Position.HasInsufficientMaterial(PlayerColor.Black)).IsTrue();
    }

    [Test]
    public async Task HasInsufficientMaterial_WhenBishopFacesOppositeColorBishop_ReturnsFalse()
    {
        var game = new Game(Fen.Parse("1b2k3/8/8/8/8/8/8/4KB2 w - - 0 1"));

        await Assert.That(game.Position.HasInsufficientMaterial(PlayerColor.White)).IsFalse();
        await Assert.That(game.Position.HasInsufficientMaterial(PlayerColor.Black)).IsFalse();
    }

    [Test]
    [Arguments("4k3/8/8/8/8/8/4P3/4K3 w - - 0 1", PlayerColor.White)]
    [Arguments("4k3/8/8/8/8/8/8/R3K3 w - - 0 1", PlayerColor.White)]
    [Arguments("4k3/8/8/8/8/8/8/Q3K3 w - - 0 1", PlayerColor.White)]
    [Arguments("4k3/4p3/8/8/8/8/8/4K3 w - - 0 1", PlayerColor.Black)]
    [Arguments("r3k3/8/8/8/8/8/8/4K3 w - - 0 1", PlayerColor.Black)]
    [Arguments("q3k3/8/8/8/8/8/8/4K3 w - - 0 1", PlayerColor.Black)]
    public async Task HasInsufficientMaterial_WhenSideHasPawnRookOrQueen_ReturnsFalse(string fen, PlayerColor side)
    {
        var game = new Game(Fen.Parse(fen));

        await Assert.That(game.Position.HasInsufficientMaterial(side)).IsFalse();
    }

    [Test]
    public async Task HasInsufficientMaterial_ForEveryMinorPieceMaterialSet_AgreesWithTwoSidedCheck()
    {
        var mismatches = new List<string>();
        var positions = 0;

        foreach (var (whiteKnights, whiteBishops) in MinorPieceArmies(WhiteKnightSquares, WhiteLightBishopSquares, WhiteDarkBishopSquares))
        {
            foreach (var (blackKnights, blackBishops) in MinorPieceArmies(BlackKnightSquares, BlackLightBishopSquares, BlackDarkBishopSquares))
            {
                var builder = PositionBuilder.CreateEmpty()
                    .SetPiece(Square.e1, PieceType.WhiteKing)
                    .SetPiece(Square.e8, PieceType.BlackKing)
                    .SetPieceBitboard(PieceType.WhiteKnight, whiteKnights)
                    .SetPieceBitboard(PieceType.WhiteBishop, whiteBishops)
                    .SetPieceBitboard(PieceType.BlackKnight, blackKnights)
                    .SetPieceBitboard(PieceType.BlackBishop, blackBishops);
                var game = new Game(builder.Build());
                var blackToMove = new Game(builder.SetSideToMove(PlayerColor.Black).Build());
                var fen = Fen.Format(game);
                positions++;

                if (game.Position.IsInCheck() || blackToMove.Position.IsInCheck())
                {
                    mismatches.Add($"{fen}: a king is in check");
                    continue;
                }

                var twoSided = game.Position.GetPositionStatus().HasInsufficientMaterial;
                var oneSided = game.Position.HasInsufficientMaterial(PlayerColor.White)
                    && game.Position.HasInsufficientMaterial(PlayerColor.Black);
                if (twoSided != oneSided)
                {
                    mismatches.Add($"{fen}: two-sided {twoSided}, one-sided {oneSided}");
                }
            }
        }

        await Assert.That(mismatches).IsEmpty();
        await Assert.That(positions).IsEqualTo(324);
    }

    [Test]
    public async Task HasInsufficientMaterial_RepeatedQueries_DoesNotAllocate()
    {
        var game = new Game(Fen.Parse("2b1k3/8/8/8/8/8/8/4KB2 w - - 0 1"));

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1_000, () =>
        {
            _ = game.Position.HasInsufficientMaterial(PlayerColor.White);
            _ = game.Position.HasInsufficientMaterial(PlayerColor.Black);
        });

        await Assert.That(allocated).IsEqualTo(0);
    }

    private static IEnumerable<(Bitboard Knights, Bitboard Bishops)> MinorPieceArmies(
        Square[] knightSquares, Square[] lightBishopSquares, Square[] darkBishopSquares)
    {
        for (var knights = 0; knights <= 2; knights++)
        {
            for (var bishops = 0; bishops <= 2; bishops++)
            {
                for (var darkBishops = 0; darkBishops <= bishops; darkBishops++)
                {
                    yield return (
                        Occupy(knightSquares, knights),
                        Occupy(lightBishopSquares, bishops - darkBishops) | Occupy(darkBishopSquares, darkBishops));
                }
            }
        }
    }

    private static Bitboard Occupy(Square[] squares, int count)
    {
        Bitboard occupied = 0UL;
        for (var i = 0; i < count; i++)
        {
            occupied |= Bitboard.Mask(squares[i]);
        }

        return occupied;
    }
}
