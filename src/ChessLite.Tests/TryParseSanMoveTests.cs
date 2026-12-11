using ChessLite.Movement;
using ChessLite.Parsing;

namespace ChessLite.Tests;

public class TryParseSanMoveTests
{
    private const string StartPosition = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    private const string Promotion = "1n5k/P7/8/8/8/8/8/K7 w - - 0 1";
    private const string TwoKnights = "4k3/8/8/8/8/8/3N3N/4K3 w - - 0 1";
    private const string KnightsCapture = "4k3/8/8/8/8/5p2/3N3N/4K3 w - - 0 1";

    [Test]
    [Arguments(StartPosition, "Nf3", "g1f3")]
    [Arguments(StartPosition, "e4", "e2e4")]
    [Arguments("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", "O-O", "e1g1")]
    [Arguments("r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 1", "O-O-O", "e8c8")]
    [Arguments("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1", "exd6", "e5d6")]
    [Arguments(Promotion, "a8=Q", "a7a8q")]
    [Arguments(Promotion, "axb8=N+", "a7b8n")]
    [Arguments(TwoKnights, "Nhf3", "h2f3")]
    public async Task TryParseSanMove_LegalSan_ReturnsGeneratedMove(string fen, string san, string uci)
    {
        var game = new Game(Fen.Parse(fen));
        game.TryParseUciMove(uci, out var expected);

        var found = game.TryParseSanMove(san, out var move);

        await Assert.That(found).IsTrue();
        await Assert.That(move).IsEqualTo(expected);
    }

    [Test]
    [Arguments(StartPosition, "")]
    [Arguments(StartPosition, "Nf9")]
    [Arguments(StartPosition, "e5")]
    [Arguments(StartPosition, "O-O")]
    [Arguments(TwoKnights, "Nf3")]
    [Arguments(Promotion, "a8=K")]
    public async Task TryParseSanMove_MalformedAmbiguousOrIllegalSan_ReturnsFalseAndNullMove(string fen, string san)
    {
        var game = new Game(Fen.Parse(fen));
        var before = game.Position.ZobristHash;

        var found = game.TryParseSanMove(san, out var move);

        await Assert.That(found).IsFalse();
        await Assert.That(move).IsEqualTo(Move.NullMove);
        await Assert.That(game.Position.ZobristHash).IsEqualTo(before);
    }

    [Test]
    [Arguments(Promotion, "a8Q", "a7a8q")]
    [Arguments(Promotion, "axb8N+", "a7b8n")]
    [Arguments(Promotion, "a8=q", "a7a8q")]
    [Arguments(Promotion, "axb8=r", "a7b8r")]
    [Arguments(KnightsCapture, "Nhxf3", "h2f3")]
    [Arguments(KnightsCapture, "Nd2xf3", "d2f3")]
    public async Task TryParseSanMove_AcceptedPromotionAndCaptureForms_ReturnsGeneratedMove(string fen, string san, string uci)
    {
        var game = new Game(Fen.Parse(fen));
        game.TryParseUciMove(uci, out var expected);

        var found = game.TryParseSanMove(san, out var move);

        await Assert.That(found).IsTrue();
        await Assert.That(move).IsEqualTo(expected);
    }

    [Test]
    [Arguments(Promotion, "a8q")]
    [Arguments(Promotion, "a8=k")]
    [Arguments(Promotion, "a8K")]
    [Arguments(Promotion, "a8=QN")]
    [Arguments(KnightsCapture, "Nxhf3")]
    [Arguments(KnightsCapture, "xNhf3")]
    [Arguments(KnightsCapture, "Nhf3x")]
    public async Task TryParseSanMove_RejectedPromotionAndCaptureForms_ReturnsFalse(string fen, string san)
    {
        var game = new Game(Fen.Parse(fen));

        var found = game.TryParseSanMove(san, out var move);

        await Assert.That(found).IsFalse();
        await Assert.That(move).IsEqualTo(Move.NullMove);
    }

    [Test]
    [Arguments(StartPosition, "Nxf3")]
    [Arguments(StartPosition, "exe4")]
    [Arguments(KnightsCapture, "Nhf3")]
    public async Task TryParseSanMove_CaptureMarkThatDisagreesWithTheMove_ReturnsFalse(string fen, string san)
    {
        var game = new Game(Fen.Parse(fen));

        var found = game.TryParseSanMove(san, out var move);

        await Assert.That(found).IsFalse();
        await Assert.That(move).IsEqualTo(Move.NullMove);
    }

    [Test]
    public async Task TryParseSanMove_LegalAndIllegalSan_DoesNotAllocate()
    {
        var game = new Game(Fen.Parse(TwoKnights));
        game.TryParseSanMove("Nhf3", out _);
        game.TryParseSanMove("Nf3", out _);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var legal = game.TryParseSanMove("Nhf3", out _);
        var ambiguous = game.TryParseSanMove("Nf3", out _);
        var malformed = game.TryParseSanMove("Nf9", out _);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(legal && !ambiguous && !malformed).IsTrue();
        await Assert.That(allocated).IsEqualTo(0);
    }

    [Test]
    [Arguments(StartPosition, "", "SAN '' is not a SAN move.")]
    [Arguments(StartPosition, "Nf9", "SAN 'Nf9' has no valid destination square.")]
    [Arguments(StartPosition, "Nb", "SAN 'Nb' has no valid destination square.")]
    [Arguments(StartPosition, "NB", "SAN 'NB' has no valid destination square.")]
    [Arguments(StartPosition, "Nzf3", "SAN 'Nzf3' has an invalid origin file, rank, or square.")]
    [Arguments(StartPosition, "Nf3=Q", "SAN 'Nf3=Q' has an invalid promotion.")]
    [Arguments(StartPosition, "e4q", "SAN 'e4q' has an invalid promotion.")]
    [Arguments(StartPosition, "de4", "SAN 'de4' gives an origin for a pawn move that is not a capture.")]
    [Arguments(StartPosition, "xe4", "SAN 'xe4' is a pawn capture without the pawn's file.")]
    [Arguments(StartPosition, "e5", "SAN 'e5' matches no legal move.")]
    [Arguments(StartPosition, "O-O", "SAN 'O-O' is not a legal castle.")]
    [Arguments(TwoKnights, "Nf3+", "SAN 'Nf3+' matches more than one legal move.")]
    public async Task MakeSanMove_InvalidSan_ThrowsMessageNamingTheMoveAndReason(string fen, string san, string message)
    {
        var game = new Game(Fen.Parse(fen));

        var exception = Assert.Throws<ArgumentException>(() => game.MakeSanMove(san));
        var withDelta = Assert.Throws<ArgumentException>(() => game.MakeSanMove(san, out _));

        await Assert.That(exception.Message).IsEqualTo($"{message} (Parameter 'sanMove')");
        await Assert.That(exception.ParamName).IsEqualTo("sanMove");
        await Assert.That(withDelta.Message).IsEqualTo(exception.Message);
    }
}
