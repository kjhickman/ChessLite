using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class PositionQueryTests
{
    private const string StartingFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    private const string KiwipeteFen = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1";
    private const string RookEndgameFen = "8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1";
    private const string WhiteInCheckFen = "r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1";
    private const string CheckmateFen = "rnb1kbnr/pppp1ppp/8/4p3/6Pq/5P2/PPPPP2P/RNBQKBNR w KQkq - 1 3";
    private const string StalemateFen = "7k/5Q2/6K1/8/8/8/8/8 b - - 0 1";

    [Test]
    [Arguments(StartingFen, 20, 0)]
    [Arguments(KiwipeteFen, 48, 8)]
    [Arguments(RookEndgameFen, 14, 1)]
    [Arguments(WhiteInCheckFen, 6, 0)]
    [Arguments(CheckmateFen, 0, 0)]
    public async Task WriteLegalMoves_KnownPosition_WritesEveryMoveAndCapture(string fen, int expectedMoves, int expectedCaptures)
    {
        var position = Fen.Parse(fen);
        var moves = new Move[Move.MaxLegalMoves];
        var captures = new Move[Move.MaxLegalMoves];

        var moveCount = position.WriteLegalMoves(moves);
        var captureCount = position.WriteLegalCaptures(captures);

        await Assert.That(moveCount).IsEqualTo(expectedMoves);
        await Assert.That(captureCount).IsEqualTo(expectedCaptures);
        await Assert.That(captures[..captureCount].All(capture => capture.IsCapture)).IsTrue();
        await Assert.That(captures[..captureCount].Except(moves[..moveCount])).IsEmpty();
    }

    [Test]
    [Arguments(StartingFen)]
    [Arguments(KiwipeteFen)]
    [Arguments(CheckmateFen)]
    public async Task GetLegalMoves_KnownPosition_ReturnsExactlyTheWrittenMoves(string fen)
    {
        var position = Fen.Parse(fen);
        var written = new Move[Move.MaxLegalMoves];
        var count = position.WriteLegalMoves(written);

        var moves = position.GetLegalMoves();

        await Assert.That(moves.Length).IsEqualTo(count);
        await Assert.That(moves.SequenceEqual(written[..count])).IsTrue();
    }

    [Test]
    public async Task GetLegalMoves_PositionChangesAfterTheCall_KeepsTheMovesOfTheCall()
    {
        var game = new Game();

        var moves = game.Position.GetLegalMoves();
        game.MakeUciMove("e2e4");

        await Assert.That(moves.Length).IsEqualTo(20);
        await Assert.That(moves.All(move => move.PieceType.IsWhite())).IsTrue();
    }

    [Test]
    public async Task GetLegalMoves_GameChangesBeforeTheResultIsRead_KeepsTheMovesOfTheCall()
    {
        var game = new Game();

        var moves = game.GetLegalMoves();
        game.MakeUciMove("e2e4");
        var read = moves.ToArray();

        await Assert.That(read.Length).IsEqualTo(20);
        await Assert.That(read.All(move => move.PieceType.IsWhite())).IsTrue();
    }

    [Test]
    [Arguments(Square.e2, "e2e3 e2e4")]
    [Arguments(Square.g1, "g1f3 g1h3")]
    [Arguments(Square.e1, "")]
    [Arguments(Square.e4, "")]
    public async Task WriteLegalMovesFrom_StartingPosition_WritesOnlyMovesFromTheSquare(Square from, string expected)
    {
        var position = Fen.Parse(StartingFen);
        var moves = new Move[Move.MaxLegalMoves];

        var count = position.WriteLegalMovesFrom(from, moves);

        await Assert.That(string.Join(' ', moves[..count].Select(move => move.ToString()).Order())).IsEqualTo(expected);
    }

    [Test]
    public async Task TryGetLegalMove_LegalAndIllegalCandidates_ResolvesOnlyTheLegalOne()
    {
        var position = Fen.Parse(StartingFen);

        var found = position.TryGetLegalMove(Square.e2, Square.e4, PromotedPieceType.None, out var push);
        var foundIllegal = position.TryGetLegalMove(Square.e2, Square.e5, PromotedPieceType.None, out var illegal);

        await Assert.That(found).IsTrue();
        await Assert.That(push.SpecialMoveType).IsEqualTo(SpecialMoveType.DoublePawnPush);
        await Assert.That(foundIllegal).IsFalse();
        await Assert.That(illegal).IsEqualTo(Move.NullMove);
    }

    [Test]
    [Arguments("e1g1", false, true)]
    [Arguments("e1h1", false, false)]
    [Arguments("e1h1", true, true)]
    [Arguments("e1g1", true, false)]
    [Arguments("e1z1", false, false)]
    public async Task TryParseUciMove_KingsideCastle_ReadsTheRequestedForm(string uci, bool chess960, bool expected)
    {
        var position = Fen.Parse(KiwipeteFen);

        var parsed = position.TryParseUciMove(uci, chess960, out var move);

        await Assert.That(parsed).IsEqualTo(expected);
        await Assert.That(move.SpecialMoveType).IsEqualTo(expected ? SpecialMoveType.ShortCastle : SpecialMoveType.None);
    }

    [Test]
    public async Task TryParseUciMove_WithoutChess960Flag_ReadsStandardForm()
    {
        var position = Fen.Parse(StartingFen);

        var parsed = position.TryParseUciMove("g1f3", out var move);

        await Assert.That(parsed).IsTrue();
        await Assert.That(move).IsEqualTo(Move.CreateQuiet(Square.g1, Square.f3, PieceType.WhiteKnight));
    }

    [Test]
    [Arguments(StartingFen, false)]
    [Arguments(WhiteInCheckFen, true)]
    [Arguments(CheckmateFen, true)]
    [Arguments(StalemateFen, false)]
    public async Task IsInCheck_KnownPosition_ReportsCheckOnTheSideToMove(string fen, bool expected)
    {
        await Assert.That(Fen.Parse(fen).IsInCheck()).IsEqualTo(expected);
    }

    [Test]
    [Arguments("4k3/8/8/8/8/8/8/4K3 w - - 0 1", true)]
    [Arguments("4k3/8/8/8/8/8/8/3NK3 w - - 0 1", true)]
    [Arguments("4kb2/8/8/8/8/8/8/2B1K3 w - - 0 1", true)]
    [Arguments("4kb2/8/8/8/8/8/8/3BK3 w - - 0 1", false)]
    [Arguments("4k3/8/8/8/8/8/8/2NNK3 w - - 0 1", false)]
    [Arguments("4k3/8/8/8/8/8/4P3/4K3 w - - 0 1", false)]
    [Arguments(StartingFen, false)]
    public async Task HasInsufficientMaterial_BothSides_HoldsWhenNeitherSideCanMate(string fen, bool expected)
    {
        var position = Fen.Parse(fen);
        var eachSide = position.HasInsufficientMaterial(PlayerColor.White) && position.HasInsufficientMaterial(PlayerColor.Black);

        await Assert.That(position.HasInsufficientMaterial()).IsEqualTo(expected);
        await Assert.That(eachSide).IsEqualTo(expected);
    }

    [Test]
    [Arguments(StartingFen, false, false, false)]
    [Arguments(WhiteInCheckFen, true, false, false)]
    [Arguments(CheckmateFen, true, true, false)]
    [Arguments(StalemateFen, false, false, true)]
    public async Task GetPositionStatus_KnownPosition_ReportsCheckMateAndStalemate(string fen, bool inCheck, bool checkmate, bool stalemate)
    {
        var status = Fen.Parse(fen).GetPositionStatus();

        await Assert.That(status.IsInCheck).IsEqualTo(inCheck);
        await Assert.That(status.IsCheckmate).IsEqualTo(checkmate);
        await Assert.That(status.IsStalemate).IsEqualTo(stalemate);
        await Assert.That(status.HasInsufficientMaterial).IsFalse();
    }

    [Test]
    [Arguments(KnownFens.Initial, 3)]
    [Arguments(KnownFens.Kiwipete, 3)]
    [Arguments(KnownFens.CpwPosition3, 5)]
    [Arguments(KnownFens.CpwPosition4, 3)]
    [Arguments(KnownFens.CpwPosition5, 3)]
    [Arguments("8/8/8/2k5/2pP4/8/B7/4K3 b - d3 0 3", 4)]
    [Arguments("1R6/2N5/8/k7/pP6/K7/8/8 b - b3 0 1", 2)]
    public async Task GetPositionStatus_EveryPositionInPerftTree_MatchesCheckAndLegalMoves(string fen, int depth)
    {
        var game = new Game(Fen.Parse(fen));
        var mismatches = new List<string>();

        var positions = LegalMoveTree.VisitPositions(game, depth, legalMoves =>
        {
            var position = game.Position;
            var status = position.GetPositionStatus();
            var inCheck = position.IsInCheck();
            if (status.IsInCheck != inCheck || status.HasLegalMoves != (legalMoves.Length > 0))
            {
                mismatches.Add($"{Fen.Format(position)}: status reported IsInCheck={status.IsInCheck} and HasLegalMoves={status.HasLegalMoves}, but IsInCheck() returned {inCheck} and WriteLegalMoves() returned {legalMoves.Length}");
            }
        });

        await Assert.That(positions).IsGreaterThan(0);
        await Assert.That(mismatches).IsEmpty();
    }
}
