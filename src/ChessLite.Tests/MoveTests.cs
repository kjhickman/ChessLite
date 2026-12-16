using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class MoveTests
{
    [Test]
    public async Task NullMove_ComparedWithDefault_IsEqual()
    {
        await Assert.That(Move.NullMove).IsEqualTo(default(Move));
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Format_NullMove_ReturnsFourZeros(bool chess960)
    {
        await Assert.That(Uci.Format(Move.NullMove, chess960)).IsEqualTo("0000");
    }

    [Test]
    public async Task ToString_NullMove_ReturnsFourZeros()
    {
        await Assert.That(Move.NullMove.ToString()).IsEqualTo("0000");
    }

    [Test]
    public async Task ToString_KnightPromotion_UsesUciKnightLetter()
    {
        var move = Move.CreatePromotion(Square.e7, Square.e8, PieceType.WhitePawn, PromotedPieceType.Knight);

        await Assert.That(move.ToString()).IsEqualTo("e7e8n");
    }

    [Test]
    [Arguments("4k3/8/8/8/4P3/8/8/4K3 w - - 0 1", "e4e5", PieceType.None)]
    [Arguments("4k3/8/8/3n4/4P3/8/8/4K3 w - - 0 1", "e4d5", PieceType.BlackKnight)]
    [Arguments("4k3/8/8/8/3p4/4N3/8/4K3 b - - 0 1", "d4e3", PieceType.WhiteKnight)]
    [Arguments("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1", "e5d6", PieceType.BlackPawn)]
    [Arguments("1n2k3/P7/8/8/8/8/8/4K3 w - - 0 1", "a7b8q", PieceType.BlackKnight)]
    [Arguments("1n2k3/P7/8/8/8/8/8/4K3 w - - 0 1", "a7a8q", PieceType.None)]
    public async Task CapturedPieceType_LegalMove_ReturnsThePieceTheMoveRemoves(string fen, string uci, PieceType expected)
    {
        var game = new Game(Fen.Parse(fen));

        var found = game.Position.TryParseUciMove(uci, out var move);

        await Assert.That(found).IsTrue();
        await Assert.That(move.CapturedPieceType).IsEqualTo(expected);
    }

    [Test]
    public async Task CaptureSquare_WhiteEnPassant_ReturnsSquareBehindTarget()
    {
        var game = new Game(Fen.Parse("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1"));

        var found = game.Position.TryGetLegalMove(Square.e5, Square.d6, PromotedPieceType.None, out var move);

        await Assert.That(found).IsTrue();
        await Assert.That(move.CaptureSquare).IsEqualTo(Square.d5);
    }

    [Test]
    public async Task CaptureSquare_BlackEnPassant_ReturnsSquareBehindTarget()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/3Pp3/8/8/4K3 b - d3 0 1"));

        var found = game.Position.TryGetLegalMove(Square.e4, Square.d3, PromotedPieceType.None, out var move);

        await Assert.That(found).IsTrue();
        await Assert.That(move.CaptureSquare).IsEqualTo(Square.d4);
    }

    [Test]
    public async Task CaptureSquare_OrdinaryCapture_ReturnsTargetSquare()
    {
        var game = new Game(Fen.Parse("r1bqkbnr/pppp1ppp/2n5/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 2 3"));

        var found = game.Position.TryGetLegalMove(Square.f3, Square.e5, PromotedPieceType.None, out var move);

        await Assert.That(found).IsTrue();
        await Assert.That(move.CaptureSquare).IsEqualTo(Square.e5);
    }

    [Test]
    [Arguments(Square.e1, Square.h1, true)]
    [Arguments(Square.e8, Square.h8, false)]
    public async Task CreateCastle_OrthodoxKingsideSquares_EqualsCreateShortCastle(Square king, Square rook, bool isWhite)
    {
        await Assert.That(Move.CreateCastle(king, rook)).IsEqualTo(Move.CreateShortCastle(isWhite ? PlayerColor.White : PlayerColor.Black));
    }

    [Test]
    [Arguments(Square.e1, Square.a1, true)]
    [Arguments(Square.e8, Square.a8, false)]
    public async Task CreateCastle_OrthodoxQueensideSquares_EqualsCreateLongCastle(Square king, Square rook, bool isWhite)
    {
        await Assert.That(Move.CreateCastle(king, rook)).IsEqualTo(Move.CreateLongCastle(isWhite ? PlayerColor.White : PlayerColor.Black));
    }

    [Test]
    [Arguments(0, PieceType.WhiteKing)]
    [Arguments(7, PieceType.BlackKing)]
    public async Task CreateCastle_EveryKingAndRookSquareOnABackRank_KeepsTheKingDestinationAndRookSquares(int rank, PieceType king)
    {
        var mismatches = new List<string>();
        for (var kingFile = 0; kingFile < 8; kingFile++)
        {
            for (var rookFile = 0; rookFile < 8; rookFile++)
            {
                if (rookFile == kingFile)
                {
                    continue;
                }

                var kingFrom = SquareExtensions.FromRankFile(rank, kingFile);
                var rookFrom = SquareExtensions.FromRankFile(rank, rookFile);
                var isShort = rookFile > kingFile;
                var expected = (
                    kingFrom,
                    SquareExtensions.FromRankFile(rank, isShort ? 6 : 2),
                    king,
                    isShort ? SpecialMoveType.ShortCastle : SpecialMoveType.LongCastle,
                    (rookFrom, SquareExtensions.FromRankFile(rank, isShort ? 5 : 3)));

                var move = Move.CreateCastle(kingFrom, rookFrom);

                var actual = (move.From, move.To, move.PieceType, move.SpecialMoveType, move.GetCastlingRookSquares());
                if (actual != expected || move.IsCapture || move.PromotedPieceType != PromotedPieceType.None)
                {
                    mismatches.Add($"{kingFrom} {rookFrom}: expected {expected}, got {actual}");
                }
            }
        }

        await Assert.That(mismatches).IsEmpty();
    }
}
