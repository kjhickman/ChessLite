using ChessLite.Parsing;

namespace ChessLite.Tests;

public class GameStatusTests
{
    [Test]
    public async Task GetPositionStatus_WhenStartingPosition_ReturnsOngoingPositionFacts()
    {
        var status = new Position().GetPositionStatus();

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

        var status = game.Position.GetPositionStatus();

        await Assert.That(status.IsInCheck).IsTrue();
        await Assert.That(status.HasLegalMoves).IsTrue();
        await Assert.That(status.IsCheckmate).IsFalse();
    }

    [Test]
    public async Task GetPositionStatus_WhenCheckmate_ReportsCheckmate()
    {
        var game = new Game(Fen.Parse("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1"));

        var status = game.Position.GetPositionStatus();

        await Assert.That(status.IsInCheck).IsTrue();
        await Assert.That(status.HasLegalMoves).IsFalse();
        await Assert.That(status.IsCheckmate).IsTrue();
        await Assert.That(status.IsStalemate).IsFalse();
    }

    [Test]
    public async Task GetPositionStatus_WhenStalemate_ReportsStalemate()
    {
        var game = new Game(Fen.Parse("k7/8/1Q6/8/8/8/8/7K b - - 0 1"));

        var status = game.Position.GetPositionStatus();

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

        var status = game.Position.GetPositionStatus();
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

        var status = game.Position.GetPositionStatus();
        var outcome = game.GetOutcome();

        await Assert.That(status.HasInsufficientMaterial).IsTrue();
        await Assert.That(outcome.HasValue).IsTrue();
        await Assert.That(outcome!.Value.Termination).IsEqualTo(GameTermination.InsufficientMaterial);
    }

    [Test]
    public async Task GetOutcome_WhenBishopsAreOnOppositeColorComplexes_ReturnsOngoing()
    {
        var game = new Game(Fen.Parse("5K2/8/8/1B6/8/k7/8/6b1 w - - 0 39"));

        var status = game.Position.GetPositionStatus();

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
        var game = new Game(Fen.Parse(KnightShuffle.Fen));
        KnightShuffle.Play(game, plies: 8);

        var claims = game.GetCurrentDrawClaims();

        await Assert.That(game.GetRepetitionCount()).IsEqualTo(3);
        await Assert.That(claims).IsEqualTo(DrawClaim.ThreefoldRepetition);
        await Assert.That(game.GetOutcome()).IsNull();
    }

    [Test]
    public async Task GetCurrentDrawClaims_WhenBothConditionsAreMet_ReturnsBothClaims()
    {
        var game = new Game(Fen.Parse("4k1n1/8/8/8/8/8/8/1N2K3 w - - 92 1"));
        KnightShuffle.Play(game, plies: 8);

        var claims = game.GetCurrentDrawClaims();

        await Assert.That(claims).IsEqualTo(DrawClaim.ThreefoldRepetition | DrawClaim.FiftyMoveRule);
        await Assert.That(game.GetOutcome()).IsNull();
    }

    [Test]
    public async Task GetOutcome_WhenPositionRepeatsFiveTimes_ReturnsAutomaticDraw()
    {
        var game = new Game(Fen.Parse(KnightShuffle.Fen));
        KnightShuffle.Play(game, plies: 16);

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
        KnightShuffle.Play(game, plies: 4);
        for (var i = 0; i < 3; i++)
        {
            game.MakeMoveUnchecked(KnightShuffle.Cycle[i]);
        }
        var fenBefore = Fen.Format(game);
        var hashBefore = game.Position.ZobristHash;
        var historyCountBefore = game.GetMoveHistory().Count();
        var repetitionCountBefore = game.GetRepetitionCount();

        var claims = game.GetProspectiveDrawClaims(KnightShuffle.Cycle[3]);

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
        var found = game.Position.TryGetLegalMove(Square.a1, Square.a2, PromotedPieceType.None, out var move);
        await Assert.That(found).IsTrue();

        var claims = game.GetProspectiveDrawClaims(move);

        await Assert.That(claims).IsEqualTo(DrawClaim.FiftyMoveRule);
    }

    [Test]
    public async Task GetProspectiveDrawClaims_WhenPawnMoveResetsClock_ReturnsNone()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/8/8/4P3/4K3 w - - 99 50"));
        var found = game.Position.TryGetLegalMove(Square.e2, Square.e3, PromotedPieceType.None, out var move);
        await Assert.That(found).IsTrue();

        var claims = game.GetProspectiveDrawClaims(move);

        await Assert.That(claims).IsEqualTo(DrawClaim.None);
    }

    [Test]
    public async Task GetProspectiveDrawClaims_WhenCaptureResetsClock_ReturnsNone()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/8/8/r7/R3K3 w - - 99 50"));
        var found = game.Position.TryGetLegalMove(Square.a1, Square.a2, PromotedPieceType.None, out var move);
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
    public async Task StatusQueries_WhenWarmedAndCapacityReserved_DoesNotAllocate()
    {
        var game = new Game(Fen.Parse("4k1n1/8/8/8/8/8/8/1N2K3 w - - 92 1"), historyCapacity: 8);
        KnightShuffle.Play(game, plies: 4);
        for (var i = 0; i < 3; i++)
        {
            game.MakeMoveUnchecked(KnightShuffle.Cycle[i]);
        }

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1_000, () =>
        {
            _ = game.Position.GetPositionStatus();
            _ = game.GetRepetitionCount();
            _ = game.GetCurrentDrawClaims();
            _ = game.GetProspectiveDrawClaims(KnightShuffle.Cycle[3]);
            _ = game.GetOutcome();
        });

        await Assert.That(allocated).IsEqualTo(0);
    }
}
