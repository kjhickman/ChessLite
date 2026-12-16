using ChessLite.Parsing;

namespace ChessLite.Tests;

public class TryResetPositionTests
{
    private const string MostLegalMoves = "R6R/3Q4/1Q4Q1/4Q3/2Q4Q/Q4Q2/pp1Q4/kBNN1KB1 w - - 0 1";

    [Test]
    public async Task TryResetPosition_AfterMoves_SetsThePositionAndClearsHistory()
    {
        var game = new Game();
        game.MakeUciMove("g1f3");
        game.MakeUciMove("g8f6");

        var reset = game.TryResetPosition(KnownFens.Kiwipete);

        await Assert.That(reset).IsTrue();
        await Assert.That(Fen.Format(game)).IsEqualTo(KnownFens.Kiwipete);
        await Assert.That(game.GetMoveHistory().Count()).IsEqualTo(0);
        var exception = Assert.Throws<InvalidOperationException>(game.UndoMove);
        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task TryResetPosition_EveryPerftPositionInTurn_MatchesFenParse()
    {
        var game = new Game();
        var mismatched = new List<string>();
        foreach (var fen in PerftCase.All().Select(load => load().Fen).Append(MostLegalMoves))
        {
            var expected = Fen.Parse(fen);
            if (!game.TryResetPosition(fen)
                || game.Position != expected
                || game.Position.ZobristHash != expected.ZobristHash
                || game.Position.PawnKey != expected.PawnKey
                || game.Position.LegalEnPassantTarget != expected.LegalEnPassantTarget
                || !game.Position.GetLegalMoves().SequenceEqual(expected.GetLegalMoves()))
            {
                mismatched.Add(fen);
            }
        }

        await Assert.That(mismatched).IsEmpty();
    }

    [Test]
    [Arguments("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPP/RNBQKBNR w KQkq - 0 1")]
    [Arguments("rnbq1bnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQ - 0 1")]
    [Arguments("R6R/3Q4/1Q4Q1/4Q3/2Q4Q/Q4Q2/3Q4/kBNN1KB1 w - - 0 1")]
    public async Task TryResetPosition_WhenFenTryParseRejectsTheFen_ReturnsFalseAndKeepsTheGame(string fen)
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        var before = Fen.Format(game);

        var reset = game.TryResetPosition(fen);

        await Assert.That(reset).IsFalse();
        await Assert.That(Fen.TryParse(fen, out _)).IsFalse();
        await Assert.That(Fen.Format(game)).IsEqualTo(before);
        await Assert.That(game.GetMoveHistory().Count()).IsEqualTo(1);
    }

    [Test]
    [Arguments(KnownFens.Initial)]
    [Arguments(KnownFens.Kiwipete)]
    [Arguments(KnownFens.CpwPosition3)]
    [Arguments("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3")]
    public async Task TryResetPosition_WhenWarmed_DoesNotAllocate(string fen)
    {
        var game = new Game();

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1_000, () => _ = game.TryResetPosition(fen));

        await Assert.That(allocated).IsEqualTo(0);
    }
}
