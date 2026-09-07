using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class GameStatusTests
{
    private const string RepetitionFen = "4k1n1/8/8/8/8/8/8/1N2K3 w - - 0 1";

    private static readonly Move[] RepetitionCycle =
    [
        Move.CreateQuiet(Square.b1, Square.d2, PieceType.WhiteKnight),
        Move.CreateQuiet(Square.g8, Square.f6, PieceType.BlackKnight),
        Move.CreateQuiet(Square.d2, Square.b1, PieceType.WhiteKnight),
        Move.CreateQuiet(Square.f6, Square.g8, PieceType.BlackKnight),
    ];

    [Test]
    public async Task GetPositionStatus_WhenStartingPosition_ReturnsOngoingPositionFacts()
    {
        var status = new Game().GetPositionStatus();

        await Assert.That(status.IsInCheck).IsFalse();
        await Assert.That(status.HasLegalMoves).IsTrue();
        await Assert.That(status.IsCheckmate).IsFalse();
        await Assert.That(status.IsStalemate).IsFalse();
        await Assert.That(status.HasInsufficientMaterial).IsFalse();
    }

    [Test]
    public async Task GetPositionStatus_WhenInCheckWithLegalMoves_ReportsCheckOnly()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/8/8/8/K3R3 b - - 0 1"));

        var status = game.GetPositionStatus();

        await Assert.That(status.IsInCheck).IsTrue();
        await Assert.That(status.HasLegalMoves).IsTrue();
        await Assert.That(status.IsCheckmate).IsFalse();
    }

    [Test]
    public async Task GetPositionStatus_WhenCheckmate_ReportsCheckmate()
    {
        var game = new Game(Fen.Parse("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1"));

        var status = game.GetPositionStatus();

        await Assert.That(status.IsInCheck).IsTrue();
        await Assert.That(status.HasLegalMoves).IsFalse();
        await Assert.That(status.IsCheckmate).IsTrue();
        await Assert.That(status.IsStalemate).IsFalse();
    }

    [Test]
    public async Task GetPositionStatus_WhenStalemate_ReportsStalemate()
    {
        var game = new Game(Fen.Parse("k7/8/1Q6/8/8/8/8/7K b - - 0 1"));

        var status = game.GetPositionStatus();

        await Assert.That(status.IsInCheck).IsFalse();
        await Assert.That(status.HasLegalMoves).IsFalse();
        await Assert.That(status.IsStalemate).IsTrue();
    }

    [Test]
    public async Task GetOutcome_WhenWhiteHasCheckmated_ReturnsWhiteWinner()
    {
        var game = new Game(Fen.Parse("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1"));

        var outcome = game.GetOutcome();

        await Assert.That(outcome.HasValue).IsTrue();
        await Assert.That(outcome!.Value.Winner).IsEqualTo(PlayerColor.White);
        await Assert.That(outcome.Value.Termination).IsEqualTo(GameTermination.Checkmate);
        await Assert.That(outcome.Value.IsDraw).IsFalse();
    }

    [Test]
    public async Task GetOutcome_WhenBlackHasCheckmated_ReturnsBlackWinner()
    {
        var game = new Game();
        game.MakeUciMove("f2f3");
        game.MakeUciMove("e7e5");
        game.MakeUciMove("g2g4");
        game.MakeUciMove("d8h4");

        var outcome = game.GetOutcome();

        await Assert.That(outcome.HasValue).IsTrue();
        await Assert.That(outcome!.Value.Winner).IsEqualTo(PlayerColor.Black);
        await Assert.That(outcome.Value.Termination).IsEqualTo(GameTermination.Checkmate);
    }

    [Test]
    [Arguments(100)]
    [Arguments(150)]
    public async Task GetOutcome_WhenCheckmateAtMoveCountThreshold_ReturnsCheckmate(int halfmoveClock)
    {
        var game = new Game(Fen.Parse($"7k/6Q1/6K1/8/8/8/8/8 b - - {halfmoveClock} 76"));

        var outcome = game.GetOutcome();

        await Assert.That(outcome.HasValue).IsTrue();
        await Assert.That(outcome!.Value.Winner).IsEqualTo(PlayerColor.White);
        await Assert.That(outcome.Value.Termination).IsEqualTo(GameTermination.Checkmate);
        await Assert.That(game.GetCurrentDrawClaims()).IsEqualTo(DrawClaim.None);
    }

    [Test]
    public async Task GetOutcome_WhenStalemate_ReturnsDraw()
    {
        var game = new Game(Fen.Parse("k7/8/1Q6/8/8/8/8/7K b - - 0 1"));

        var outcome = game.GetOutcome();

        await Assert.That(outcome.HasValue).IsTrue();
        await Assert.That(outcome!.Value.Winner).IsNull();
        await Assert.That(outcome.Value.Termination).IsEqualTo(GameTermination.Stalemate);
        await Assert.That(outcome.Value.IsDraw).IsTrue();
    }

    [Test]
    public async Task GetOutcome_WhenMaterialIsInsufficient_ReturnsDraw()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/8/8/8/4K3 w - - 100 1"));

        var status = game.GetPositionStatus();
        var outcome = game.GetOutcome();

        await Assert.That(status.HasInsufficientMaterial).IsTrue();
        await Assert.That(game.GetCurrentDrawClaims()).IsEqualTo(DrawClaim.None);
        await Assert.That(outcome.HasValue).IsTrue();
        await Assert.That(outcome!.Value.Termination).IsEqualTo(GameTermination.InsufficientMaterial);
    }

    [Test]
    public async Task GetOutcome_WhenAllBishopsAreOnSameColorComplex_ReturnsInsufficientMaterialDraw()
    {
        var game = new Game(Fen.Parse("5K2/8/8/1B6/8/k7/6b1/8 w - - 0 39"));

        var status = game.GetPositionStatus();
        var outcome = game.GetOutcome();

        await Assert.That(status.HasInsufficientMaterial).IsTrue();
        await Assert.That(outcome.HasValue).IsTrue();
        await Assert.That(outcome!.Value.Termination).IsEqualTo(GameTermination.InsufficientMaterial);
    }

    [Test]
    public async Task GetOutcome_WhenBishopsAreOnOppositeColorComplexes_ReturnsOngoing()
    {
        var game = new Game(Fen.Parse("5K2/8/8/1B6/8/k7/8/6b1 w - - 0 39"));

        var status = game.GetPositionStatus();

        await Assert.That(status.HasInsufficientMaterial).IsFalse();
        await Assert.That(game.GetOutcome()).IsNull();
    }

    [Test]
    public async Task GetCurrentDrawClaims_WhenHalfmoveClockIsOneHundred_ReturnsFiftyMoveClaim()
    {
        var game = new Game(Fen.Parse("4k2r/8/8/8/8/8/8/R3K3 w - - 100 51"));

        var claims = game.GetCurrentDrawClaims();

        await Assert.That(claims).IsEqualTo(DrawClaim.FiftyMoveRule);
        await Assert.That(game.GetOutcome()).IsNull();
    }

    [Test]
    public async Task GetOutcome_WhenHalfmoveClockIsOneHundredFifty_ReturnsAutomaticDraw()
    {
        var game = new Game(Fen.Parse("4k2r/8/8/8/8/8/8/R3K3 w - - 150 76"));

        var outcome = game.GetOutcome();

        await Assert.That(outcome.HasValue).IsTrue();
        await Assert.That(outcome!.Value.Winner).IsNull();
        await Assert.That(outcome.Value.Termination).IsEqualTo(GameTermination.SeventyFiveMoveRule);
        await Assert.That(game.GetCurrentDrawClaims()).IsEqualTo(DrawClaim.None);
    }

    [Test]
    public async Task GetCurrentDrawClaims_WhenPositionRepeatsThreeTimes_ReturnsThreefoldClaim()
    {
        var game = new Game(Fen.Parse(RepetitionFen));
        MakeCycles(game, cycleCount: 2);

        var claims = game.GetCurrentDrawClaims();

        await Assert.That(game.GetRepetitionCount()).IsEqualTo(3);
        await Assert.That(claims).IsEqualTo(DrawClaim.ThreefoldRepetition);
        await Assert.That(game.GetOutcome()).IsNull();
    }

    [Test]
    public async Task GetCurrentDrawClaims_WhenBothConditionsAreMet_ReturnsBothClaims()
    {
        var game = new Game(Fen.Parse("4k1n1/8/8/8/8/8/8/1N2K3 w - - 92 1"));
        MakeCycles(game, cycleCount: 2);

        var claims = game.GetCurrentDrawClaims();

        await Assert.That(claims).IsEqualTo(DrawClaim.ThreefoldRepetition | DrawClaim.FiftyMoveRule);
        await Assert.That(game.GetOutcome()).IsNull();
    }

    [Test]
    public async Task GetOutcome_WhenPositionRepeatsFiveTimes_ReturnsAutomaticDraw()
    {
        var game = new Game(Fen.Parse(RepetitionFen));
        MakeCycles(game, cycleCount: 4);

        var outcome = game.GetOutcome();

        await Assert.That(game.GetRepetitionCount()).IsEqualTo(5);
        await Assert.That(game.GetCurrentDrawClaims()).IsEqualTo(DrawClaim.None);
        await Assert.That(outcome.HasValue).IsTrue();
        await Assert.That(outcome!.Value.Termination).IsEqualTo(GameTermination.FivefoldRepetition);
    }

    [Test]
    public async Task GetProspectiveDrawClaims_WhenMoveCreatesBothClaims_ReturnsBothAndRestoresGame()
    {
        var game = new Game(Fen.Parse("4k1n1/8/8/8/8/8/8/1N2K3 w - - 92 1"), historyCapacity: 8);
        MakeCycles(game, cycleCount: 1);
        for (var i = 0; i < 3; i++)
        {
            game.MakeMoveUnchecked(RepetitionCycle[i]);
        }
        var fenBefore = Fen.Format(game);
        var hashBefore = game.Position.ZobristHash;
        var historyCountBefore = game.GetMoveHistory().Count();
        var repetitionCountBefore = game.GetRepetitionCount();

        var claims = game.GetProspectiveDrawClaims(RepetitionCycle[3]);

        await Assert.That(claims).IsEqualTo(DrawClaim.ThreefoldRepetition | DrawClaim.FiftyMoveRule);
        await Assert.That(Fen.Format(game)).IsEqualTo(fenBefore);
        await Assert.That(game.Position.ZobristHash).IsEqualTo(hashBefore);
        await Assert.That(game.GetMoveHistory().Count()).IsEqualTo(historyCountBefore);
        await Assert.That(game.GetRepetitionCount()).IsEqualTo(repetitionCountBefore);
    }

    [Test]
    public async Task GetProspectiveDrawClaims_WhenQuietMoveReachesOneHundredHalfmoves_ReturnsFiftyMoveClaim()
    {
        var game = new Game(Fen.Parse("4k2r/8/8/8/8/8/8/R3K3 w - - 99 50"));
        var found = game.TryGetLegalMove(Square.a1, Square.a2, PromotedPieceType.None, out var move);
        await Assert.That(found).IsTrue();

        var claims = game.GetProspectiveDrawClaims(move);

        await Assert.That(claims).IsEqualTo(DrawClaim.FiftyMoveRule);
    }

    [Test]
    public async Task GetProspectiveDrawClaims_WhenPawnMoveResetsClock_ReturnsNone()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/8/8/4P3/4K3 w - - 99 50"));
        var found = game.TryGetLegalMove(Square.e2, Square.e3, PromotedPieceType.None, out var move);
        await Assert.That(found).IsTrue();

        var claims = game.GetProspectiveDrawClaims(move);

        await Assert.That(claims).IsEqualTo(DrawClaim.None);
    }

    [Test]
    public async Task GetProspectiveDrawClaims_WhenCaptureResetsClock_ReturnsNone()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/8/8/r7/R3K3 w - - 99 50"));
        var found = game.TryGetLegalMove(Square.a1, Square.a2, PromotedPieceType.None, out var move);
        await Assert.That(found).IsTrue();

        var claims = game.GetProspectiveDrawClaims(move);

        await Assert.That(claims).IsEqualTo(DrawClaim.None);
    }

    [Test]
    public async Task GetProspectiveDrawClaims_WhenMoveIsNull_ThrowsArgumentException()
    {
        var game = new Game();

        var exception = Assert.Throws<ArgumentException>(() => game.GetProspectiveDrawClaims(Move.NullMove));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task StatusQueries_WhenWarmedAndCapacityReserved_DoNotAllocate()
    {
        var game = new Game(Fen.Parse("4k1n1/8/8/8/8/8/8/1N2K3 w - - 92 1"), historyCapacity: 8);
        MakeCycles(game, cycleCount: 1);
        for (var i = 0; i < 3; i++)
        {
            game.MakeMoveUnchecked(RepetitionCycle[i]);
        }

        _ = game.GetPositionStatus();
        _ = game.GetRepetitionCount();
        _ = game.GetCurrentDrawClaims();
        _ = game.GetProspectiveDrawClaims(RepetitionCycle[3]);
        _ = game.GetOutcome();

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            _ = game.GetPositionStatus();
            _ = game.GetRepetitionCount();
            _ = game.GetCurrentDrawClaims();
            _ = game.GetProspectiveDrawClaims(RepetitionCycle[3]);
            _ = game.GetOutcome();
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsEqualTo(0);
    }

    private static void MakeCycles(Game game, int cycleCount)
    {
        for (var cycle = 0; cycle < cycleCount; cycle++)
        {
            foreach (var move in RepetitionCycle)
            {
                game.MakeMoveUnchecked(move);
            }
        }
    }
}
