using ChessLite.Parsing;
using static ChessLite.Tests.PolyglotBytes;

namespace ChessLite.Tests;

public class PolyglotTests
{
    private const string OrthodoxRooks = "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1";
    private const string Promotion = "4k3/P7/8/8/8/8/8/4K3 w - - 0 1";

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

    [Test]
    public async Task TryDecodeMove_KingOntoCastlingRook_ReturnsCastle()
    {
        var decoded = Polyglot.TryDecodeMove(Fen.Parse(OrthodoxRooks), Encode("e1h1"), out var move);

        await Assert.That(decoded).IsTrue();
        await Assert.That(move).IsEqualTo(Move.CreateCastle(Square.e1, Square.h1));
    }

    [Test]
    [Arguments("w", "e1g1", Square.e1, Square.h1)]
    [Arguments("w", "e1c1", Square.e1, Square.a1)]
    [Arguments("b", "e8g8", Square.e8, Square.h8)]
    [Arguments("b", "e8c8", Square.e8, Square.a8)]
    public async Task TryDecodeMove_KingOntoCastlingDestination_ReturnsCastle(string side, string bookMove, Square king, Square rook)
    {
        var position = Fen.Parse($"r3k2r/8/8/8/8/8/8/R3K2R {side} KQkq - 0 1");

        var decoded = Polyglot.TryDecodeMove(position, Encode(bookMove), out var move);

        await Assert.That(decoded).IsTrue();
        await Assert.That(move).IsEqualTo(Move.CreateCastle(king, rook));
    }

    [Test]
    [Arguments("NoCastlingRight", "4k3/8/8/8/8/8/8/4K2R w - - 0 1")]
    [Arguments("ThroughCheck", "4kr2/8/8/8/8/8/8/4K2R w K - 0 1")]
    public async Task TryDecodeMove_KingOntoDestinationOfIllegalCastle_ReturnsFalseAndNullMove(string _, string fen)
    {
        var decoded = Polyglot.TryDecodeMove(Fen.Parse(fen), Encode("e1g1"), out var move);

        await Assert.That(decoded).IsFalse();
        await Assert.That(move).IsEqualTo(Move.NullMove);
    }

    [Test]
    public async Task TryDecodeMove_KingOneSquareFromCastlingDestination_ReturnsKingMove()
    {
        var decoded = Polyglot.TryDecodeMove(Fen.Parse("1k6/8/8/8/8/8/8/5K1R w H - 0 1"), Encode("f1g1"), out var move);

        await Assert.That(decoded).IsTrue();
        await Assert.That(move.SpecialMoveType).IsEqualTo(SpecialMoveType.None);
    }

    [Test]
    [Arguments(1, PromotedPieceType.Knight)]
    [Arguments(2, PromotedPieceType.Bishop)]
    [Arguments(3, PromotedPieceType.Rook)]
    [Arguments(4, PromotedPieceType.Queen)]
    public async Task TryDecodeMove_PromotionCode_PromotesToMatchingPiece(int code, PromotedPieceType expected)
    {
        var decoded = Polyglot.TryDecodeMove(Fen.Parse(Promotion), (ushort)(code << 12 | Encode("a7a8")), out var move);

        await Assert.That(decoded).IsTrue();
        await Assert.That(move.PromotedPieceType).IsEqualTo(expected);
    }

    [Test]
    [Arguments("PromotionCodeFive", 0x5000)]
    [Arguments("BitFifteen", 0x8000)]
    public async Task TryDecodeMove_MalformedField_ReturnsFalseAndNullMove(string _, int bits)
    {
        var decoded = Polyglot.TryDecodeMove(Fen.Parse(Promotion), (ushort)(bits | Encode("a7a8")), out var move);

        await Assert.That(decoded).IsFalse();
        await Assert.That(move).IsEqualTo(Move.NullMove);
    }

    [Test]
    [Arguments(KnownFens.Kiwipete)]
    [Arguments(KnownFens.CpwPosition5)]
    [Arguments("rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3")]
    [Arguments("rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1")]
    [Arguments("1r4kr/pppppppp/8/8/8/8/PPPPPPPP/1R4KR w HBhb - 0 1")]
    public async Task TryDecodeMove_EveryLegalMove_RoundTrips(string fen)
    {
        var position = Fen.Parse(fen);
        var legalMoves = new Move[Move.MaxLegalMoves];
        var count = position.WriteLegalMoves(legalMoves);

        var mismatches = legalMoves[..count]
            .Where(legal => !Polyglot.TryDecodeMove(position, Encode(Uci.Format(legal, chess960: true)), out var decoded)
                || decoded != legal)
            .Select(legal => Uci.Format(legal, chess960: true));

        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task TryDecodeMove_AfterWarmup_DoesNotAllocate()
    {
        var position = Fen.Parse(OrthodoxRooks);
        ushort[] bookMoves = [Encode("e1h1"), Encode("e1g1"), Encode("a1a8"), Encode("a1b2"), 0x8000 | 0x0107];
        var found = 0;

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1_000, () => found = CountDecodedMoves(position, bookMoves));

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(found).IsEqualTo(3);
    }

    private static int CountDecodedMoves(Position position, ushort[] bookMoves)
    {
        var found = 0;
        foreach (var bookMove in bookMoves)
        {
            if (Polyglot.TryDecodeMove(position, bookMove, out _))
            {
                found++;
            }
        }

        return found;
    }
}
