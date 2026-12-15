using ChessLite.Parsing;

namespace ChessLite.Tests;

public class PolyglotTests
{
    [Test]
    [Arguments(KnownFens.Initial, "", 0x463B96181691FC9CUL)]
    [Arguments("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1", "e2e4", 0x823C9B50FD114196UL)]
    [Arguments("rnbqkbnr/ppp1pppp/8/3p4/4P3/8/PPPP1PPP/RNBQKBNR w KQkq d6 0 2", "e2e4 d7d5", 0x0756B94461C50FB0UL)]
    [Arguments("rnbqkbnr/ppp1pppp/8/3pP3/8/8/PPPP1PPP/RNBQKBNR b KQkq - 0 2", "e2e4 d7d5 e4e5", 0x662FAFB965DB29D4UL)]
    [Arguments("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3", "e2e4 d7d5 e4e5 f7f5", 0x22A48B5A8E47FF78UL)]
    [Arguments("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPPKPPP/RNBQ1BNR b kq - 0 3", "e2e4 d7d5 e4e5 f7f5 e1e2", 0x652A607CA3F242C1UL)]
    [Arguments("rnbq1bnr/ppp1pkpp/8/3pPp2/8/8/PPPPKPPP/RNBQ1BNR w - - 0 4", "e2e4 d7d5 e4e5 f7f5 e1e2 e8f7", 0x00FDD303C946BDD9UL)]
    [Arguments("rnbqkbnr/p1pppppp/8/8/PpP4P/8/1P1PPPP1/RNBQKBNR b KQkq c3 0 3", "a2a4 b7b5 h2h4 b5b4 c2c4", 0x3C8123EA7B067637UL)]
    [Arguments("rnbqkbnr/p1pppppp/8/8/P6P/R1p5/1P1PPPP1/1NBQKBNR b Kkq - 0 4", "a2a4 b7b5 h2h4 b5b4 c2c4 b4c3 a1a3", 0x5C3F9B829B279560UL)]
    public async Task Key_SpecReferencePosition_MatchesSpecKey(string fen, string moves, ulong expected)
    {
        var game = new Game();
        foreach (var move in moves.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            game.MakeUciMove(move);
        }

        await Assert.That(Polyglot.Key(Fen.Parse(fen))).IsEqualTo(expected);
        await Assert.That(Polyglot.Key(game.Position)).IsEqualTo(expected);
    }

    [Test]
    public async Task Key_PinnedEnPassantCapturer_CountsEnPassantFile()
    {
        var position = Fen.Parse("4k3/8/8/KPp4r/8/8/8/8 w - c6 0 2");

        await Assert.That(position.HasLegalEnPassant).IsFalse();
        await Assert.That(Polyglot.Key(position)).IsEqualTo(0x35166A62C9D2EDC7UL);
    }

    [Test]
    [Arguments("4k3/8/8/p6P/7P/8/8/4K3 w - a6 0 2", 0xFCF6750B19E15D0BUL)]
    [Arguments("4k3/8/8/p7/p6P/8/8/4K3 b - h3 0 1", 0xCD401F55010CB03AUL)]
    public async Task Key_PawnOnOppositeEdgeFile_DoesNotCountEnPassantFile(string fen, ulong expected)
    {
        await Assert.That(Polyglot.Key(Fen.Parse(fen))).IsEqualTo(expected);
    }

    [Test]
    public async Task Key_AfterWarmup_DoesNotAllocate()
    {
        var position = Fen.Parse("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3");
        ulong key = 0;

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1_000, () => key = Polyglot.Key(position));

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(key).IsEqualTo(0x22A48B5A8E47FF78UL);
    }
}
