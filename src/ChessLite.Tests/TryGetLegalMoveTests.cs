using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class TryGetLegalMoveTests
{
    private const string StartPosition = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    private static readonly PromotedPieceType[] PromotionChoices =
    [
        PromotedPieceType.None,
        PromotedPieceType.Knight,
        PromotedPieceType.Bishop,
        PromotedPieceType.Rook,
        PromotedPieceType.Queen,
    ];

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
    public async Task TryGetLegalMove_EveryCandidate_MatchesWriteLegalMoves(string fen)
    {
        var game = new Game(Fen.Parse(fen));
        var legalMoves = new Move[218];
        var count = game.WriteLegalMoves(legalMoves);
        var mismatches = new List<string>();

        for (var from = 0; from < 64; from++)
        {
            for (var to = 0; to < 64; to++)
            {
                foreach (var promotion in PromotionChoices)
                {
                    var squareFrom = (Square)from;
                    var squareTo = (Square)to;
                    var found = game.TryGetLegalMove(squareFrom, squareTo, promotion, out var move);
                    var expected = FindMove(legalMoves, count, squareFrom, squareTo, promotion, out var generated);
                    if (found != expected || move != generated)
                    {
                        mismatches.Add($"{squareFrom}{squareTo} {promotion}: found={found}, generated={expected}");
                    }
                }
            }
        }

        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task TryGetLegalMove_InvalidSquares_ReturnsFalse()
    {
        var game = new Game();

        await Assert.That(game.TryGetLegalMove(Square.None, Square.e4, PromotedPieceType.None, out _)).IsFalse();
        await Assert.That(game.TryGetLegalMove(Square.e2, Square.None, PromotedPieceType.None, out _)).IsFalse();
        await Assert.That(game.TryGetLegalMove((Square)64, Square.e4, PromotedPieceType.None, out _)).IsFalse();
        await Assert.That(game.TryGetLegalMove(Square.e2, (Square)(-2), PromotedPieceType.None, out _)).IsFalse();
    }

    [Test]
    public async Task TryGetLegalMove_SourceEmptyOrEnemy_ReturnsFalse()
    {
        var game = new Game();

        await Assert.That(game.TryGetLegalMove(Square.e4, Square.e5, PromotedPieceType.None, out _)).IsFalse();
        await Assert.That(game.TryGetLegalMove(Square.e7, Square.e5, PromotedPieceType.None, out _)).IsFalse();
    }

    [Test]
    public async Task TryGetLegalMove_TargetOwnPieceOrEnemyKing_ReturnsFalse()
    {
        var game = new Game();
        var kingCapture = new Game(Fen.Parse("4k3/8/8/8/8/8/8/K3R3 w - - 0 1"));

        await Assert.That(game.TryGetLegalMove(Square.a1, Square.a2, PromotedPieceType.None, out _)).IsFalse();
        await Assert.That(kingCapture.TryGetLegalMove(Square.e1, Square.e8, PromotedPieceType.None, out _)).IsFalse();
    }

    [Test]
    public async Task TryGetLegalMove_PromotionMismatch_ReturnsFalse()
    {
        var game = new Game(Fen.Parse("4k3/P7/8/8/8/8/4P3/4K3 w - - 0 1"));

        await Assert.That(game.TryGetLegalMove(Square.a7, Square.a8, PromotedPieceType.None, out _)).IsFalse();
        await Assert.That(game.TryGetLegalMove(Square.a7, Square.a8, (PromotedPieceType)6, out _)).IsFalse();
        await Assert.That(game.TryGetLegalMove(Square.e2, Square.e4, PromotedPieceType.Queen, out _)).IsFalse();
        await Assert.That(game.TryGetLegalMove(Square.a7, Square.a8, PromotedPieceType.Queen, out _)).IsTrue();
    }

    [Test]
    public async Task TryGetLegalMove_PinnedPieceOffPinLine_ReturnsFalse()
    {
        var bishop = new Game(Fen.Parse("4r2k/8/8/8/8/8/4B3/4K3 w - - 0 1"));
        var rook = new Game(Fen.Parse("4r2k/8/8/8/8/8/4R3/4K3 w - - 0 1"));

        await Assert.That(bishop.TryGetLegalMove(Square.e2, Square.d3, PromotedPieceType.None, out _)).IsFalse();
        await Assert.That(rook.TryGetLegalMove(Square.e2, Square.d2, PromotedPieceType.None, out _)).IsFalse();
        await Assert.That(rook.TryGetLegalMove(Square.e2, Square.e8, PromotedPieceType.None, out _)).IsTrue();
    }

    [Test]
    public async Task TryGetLegalMove_CastlingThroughAttackedSquare_ReturnsFalse()
    {
        var game = new Game(Fen.Parse("5r1k/8/8/8/8/8/8/4K2R w K - 0 1"));

        await Assert.That(game.TryGetLegalMove(Square.e1, Square.g1, PromotedPieceType.None, out _)).IsFalse();
    }

    [Test]
    public async Task TryGetLegalMove_Castling_ReturnsCastleMove()
    {
        var game = new Game(Fen.Parse("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1"));

        var found = game.TryGetLegalMove(Square.e1, Square.g1, PromotedPieceType.None, out var move);

        await Assert.That(found).IsTrue();
        await Assert.That(move).IsEqualTo(Move.CreateShortCastle(true));
    }

    [Test]
    public async Task TryGetLegalMove_EnPassant_ReturnsEnPassantMove()
    {
        var game = new Game(Fen.Parse("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1"));

        var found = game.TryGetLegalMove(Square.e5, Square.d6, PromotedPieceType.None, out var move);

        await Assert.That(found).IsTrue();
        await Assert.That(move).IsEqualTo(Move.CreateEnPassant(Square.e5, Square.d6, isWhite: true));
    }

    [Test]
    public async Task TryGetLegalMove_AfterWarmup_DoesNotAllocate()
    {
        var game = new Game(Fen.Parse("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1"));
        var candidates = new (Square From, Square To)[]
        {
            (Square.e2, Square.e4),
            (Square.e1, Square.g1),
            (Square.e5, Square.f7),
            (Square.d5, Square.e6),
        };
        _ = CountLegalCandidates(game, candidates);

        const int iterations = 1_000;
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var found = 0;
        for (var i = 0; i < iterations; i++)
        {
            found += CountLegalCandidates(game, candidates);
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(found).IsGreaterThan(0);
    }

    private static int CountLegalCandidates(Game game, (Square From, Square To)[] candidates)
    {
        var found = 0;
        foreach (var (from, to) in candidates)
        {
            if (game.TryGetLegalMove(from, to, PromotedPieceType.None, out _))
            {
                found++;
            }
        }

        return found;
    }

    private static bool FindMove(Move[] moves, int count, Square from, Square to, PromotedPieceType promotion, out Move move)
    {
        for (var i = 0; i < count; i++)
        {
            if (moves[i].From == from && moves[i].To == to && moves[i].PromotedPieceType == promotion)
            {
                move = moves[i];
                return true;
            }
        }

        move = Move.NullMove;
        return false;
    }
}
