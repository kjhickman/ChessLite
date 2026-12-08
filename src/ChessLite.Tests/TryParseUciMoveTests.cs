using ChessLite.Movement;
using ChessLite.Parsing;

namespace ChessLite.Tests;

public class TryParseUciMoveTests
{
    private const string StartPosition = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    private const string WhiteCastling = "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1";
    private const string BlackCastling = "r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 1";
    private const string Promotion = "1n5k/P7/8/8/8/8/8/K7 w - - 0 1";

    [Test]
    [Arguments(StartPosition, "g1f3")]
    [Arguments(StartPosition, "e2e4")]
    [Arguments("r1bqkbnr/pppp1ppp/2n5/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 2 3", "f3e5")]
    [Arguments(WhiteCastling, "e1g1")]
    [Arguments(WhiteCastling, "e1c1")]
    [Arguments(BlackCastling, "e8g8")]
    [Arguments(BlackCastling, "e8c8")]
    [Arguments("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1", "e5d6")]
    [Arguments("4k3/8/8/8/3Pp3/8/8/4K3 b - d3 0 1", "e4d3")]
    [Arguments(Promotion, "a7a8q")]
    [Arguments(Promotion, "a7a8r")]
    [Arguments(Promotion, "a7a8b")]
    [Arguments(Promotion, "a7a8n")]
    [Arguments(Promotion, "a7b8q")]
    [Arguments("4r2k/8/8/8/8/8/4R3/4K3 w - - 0 1", "e2e8")]
    public async Task TryParseUciMove_LegalText_ReturnsGeneratedMove(string fen, string uci)
    {
        var game = new Game(Fen.Parse(fen));
        var legalMoves = new Move[218];
        var count = game.WriteLegalMoves(legalMoves);
        var generated = legalMoves[..count].Where(m => m.ToString() == uci).ToArray();

        var found = game.TryParseUciMove(uci, out var move);

        await Assert.That(generated.Length).IsEqualTo(1);
        await Assert.That(found).IsTrue();
        await Assert.That(move == generated[0]).IsTrue();
    }

    [Test]
    [Arguments(StartPosition)]
    [Arguments("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR b KQkq - 0 1")]
    [Arguments("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1")]
    [Arguments("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1")]
    [Arguments("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1")]
    [Arguments("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8")]
    [Arguments("r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 1")]
    [Arguments("1R6/2N5/8/k7/pP6/K7/8/8 b - b3 0 1")]
    [Arguments("8/8/8/KPpr4/8/8/8/7k w - c6 0 1")]
    [Arguments("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1")]
    [Arguments("4k3/8/8/8/4P3/8/8/4K3 b - e3 0 1")]
    [Arguments("4k3/8/8/8/8/4n3/4P3/4K3 w - - 0 1")]
    [Arguments("4k3/8/8/8/4n3/8/4P3/4K3 w - - 0 1")]
    [Arguments("1n5k/P7/8/8/8/8/8/K7 w - - 0 1")]
    [Arguments("4k3/8/8/8/8/8/p7/1R2K3 b - - 0 1")]
    [Arguments("4k3/8/8/8/8/8/8/R3K2R w KQ - 0 1")]
    [Arguments("5r1k/8/8/8/8/8/8/4K2R w K - 0 1")]
    [Arguments("4k3/8/3N4/8/8/8/8/4R2K b - - 0 1")]
    [Arguments("5R1k/6Q1/5K2/8/8/8/8/8 b - - 0 1")]
    public async Task TryParseUciMove_EveryGeneratedMove_RoundTripsToSameMove(string fen)
    {
        var game = new Game(Fen.Parse(fen));
        var legalMoves = new Move[218];
        var count = game.WriteLegalMoves(legalMoves);
        var mismatches = new List<string>();

        foreach (var generated in legalMoves[..count])
        {
            var uci = generated.ToString();
            if (!game.TryParseUciMove(uci, out var parsed) || parsed != generated)
            {
                mismatches.Add(uci);
            }
        }

        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    [Arguments("")]
    [Arguments("e2")]
    [Arguments("e2e")]
    [Arguments("e2e9")]
    [Arguments("e0e4")]
    [Arguments("i2e4")]
    [Arguments("garbage")]
    [Arguments("E2E4")]
    [Arguments("e2E4")]
    [Arguments("a7a8Q")]
    [Arguments("e2e4x")]
    [Arguments("e2e4qq")]
    [Arguments("e2-e4")]
    [Arguments(" e2e4")]
    [Arguments("e2e4 ")]
    [Arguments("0000")]
    public async Task TryParseUciMove_MalformedText_ReturnsFalseAndNullMove(string uci)
    {
        var game = new Game();

        var found = game.TryParseUciMove(uci, out var move);

        await Assert.That(found).IsFalse();
        await Assert.That(move).IsEqualTo(Move.NullMove);
    }

    [Test]
    [Arguments(StartPosition, "e2e5")]
    [Arguments(StartPosition, "e7e5")]
    [Arguments(StartPosition, "a1a2")]
    [Arguments(StartPosition, "e2e2")]
    [Arguments(StartPosition, "e1g1")]
    [Arguments(StartPosition, "g1f3q")]
    [Arguments(StartPosition, "e2e4q")]
    [Arguments("4r2k/8/8/8/8/8/4B3/4K3 w - - 0 1", "e2d3")]
    [Arguments("5r1k/8/8/8/8/8/8/4K2R w K - 0 1", "e1g1")]
    public async Task TryParseUciMove_IllegalText_ReturnsFalseAndNullMove(string fen, string uci)
    {
        var game = new Game(Fen.Parse(fen));

        var found = game.TryParseUciMove(uci, out var move);

        await Assert.That(found).IsFalse();
        await Assert.That(move).IsEqualTo(Move.NullMove);
    }

    [Test]
    [Arguments("a7a8")]
    [Arguments("a7b8")]
    public async Task TryParseUciMove_PromotionWithoutLetter_ReturnsFalse(string uci)
    {
        var game = new Game(Fen.Parse(Promotion));

        var found = game.TryParseUciMove(uci, out var move);

        await Assert.That(found).IsFalse();
        await Assert.That(move).IsEqualTo(Move.NullMove);
    }

    [Test]
    [Arguments("e7e5")]
    [Arguments("e7e4")]
    [Arguments("e7")]
    [Arguments("E7E5")]
    public async Task TryParseUciMove_AnyInput_DoesNotChangeGame(string uci)
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        var fenBefore = Fen.Format(game);
        var hashBefore = game.Position.ZobristHash;
        var historyBefore = game.GetMoveHistory().ToArray();

        _ = game.TryParseUciMove(uci, out _);

        await Assert.That(Fen.Format(game)).IsEqualTo(fenBefore);
        await Assert.That(game.Position.ZobristHash).IsEqualTo(hashBefore);
        await Assert.That(game.GetMoveHistory().ToArray()).IsEquivalentTo(historyBefore);
    }

    [Test]
    public async Task TryParseUciMove_AfterWarmup_DoesNotAllocate()
    {
        var game = new Game(Fen.Parse(Promotion));
        string[] tokens = ["a7a8q", "a7b8n", "a1b1", "a1a3", "a7a8", "a7a9", "garbage"];
        _ = CountParsedMoves(game, tokens);

        const int iterations = 1_000;
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var found = 0;
        for (var i = 0; i < iterations; i++)
        {
            found += CountParsedMoves(game, tokens);
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(found).IsEqualTo(3 * iterations);
    }

    private static int CountParsedMoves(Game game, string[] tokens)
    {
        var found = 0;
        foreach (var token in tokens)
        {
            if (game.TryParseUciMove(token, out _))
            {
                found++;
            }
        }

        return found;
    }
}
