using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class RepetitionIdentityTests
{
    [Test]
    public async Task FenParse_WhenEnPassantHasNoCandidatePawn_PreservesRawTargetButUsesCanonicalHash()
    {
        const string fenWithEnPassant = "4k3/8/8/8/4P3/8/8/4K3 b - e3 0 1";
        const string fenWithoutEnPassant = "4k3/8/8/8/4P3/8/8/4K3 b - - 0 1";

        var withEnPassant = Fen.Parse(fenWithEnPassant);
        var withoutEnPassant = Fen.Parse(fenWithoutEnPassant);

        await Assert.That(withEnPassant.EnPassantTarget).IsEqualTo(Square.e3);
        await Assert.That(withEnPassant.HasLegalEnPassant).IsFalse();
        await Assert.That(withEnPassant.LegalEnPassantTarget).IsEqualTo(Square.None);
        await Assert.That(withEnPassant.ZobristHash).IsEqualTo(withoutEnPassant.ZobristHash);
        await Assert.That(Fen.Format(withEnPassant)).IsEqualTo(fenWithEnPassant);
    }

    [Test]
    public async Task FenParseSetup_WhenSideToMoveKingIsMissing_ReportsValidationError()
    {
        var setup = Fen.ParseSetup("7k/8/8/3pP3/8/8/8/8 w - d6 0 1");

        await Assert.That(setup.Validate()).IsEqualTo(PositionValidationError.MissingWhiteKing);
    }

    [Test]
    public async Task FenParse_WhenEnPassantWouldExposeHorizontalCheck_ExcludesTargetFromHash()
    {
        const string fenWithEnPassant = "7k/8/8/r4pPK/8/8/8/8 w - f6 0 1";
        const string fenWithoutEnPassant = "7k/8/8/r4pPK/8/8/8/8 w - - 0 1";

        var withEnPassant = Fen.Parse(fenWithEnPassant);
        var withoutEnPassant = Fen.Parse(fenWithoutEnPassant);

        await Assert.That(withEnPassant.HasLegalEnPassant).IsFalse();
        await Assert.That(withEnPassant.ZobristHash).IsEqualTo(withoutEnPassant.ZobristHash);
        await Assert.That(new Game(withEnPassant).TryGetLegalMove(
            Square.g5,
            Square.f6,
            PromotedPieceType.None,
            out _)).IsFalse();
    }

    [Test]
    public async Task FenParse_WhenEnPassantWouldExposeDiagonalCheck_ExcludesTargetFromHash()
    {
        const string fenWithEnPassant = "6b1/8/8/2pP4/2K5/8/8/7k w - c6 0 1";
        const string fenWithoutEnPassant = "6b1/8/8/2pP4/2K5/8/8/7k w - - 0 1";

        var withEnPassant = Fen.Parse(fenWithEnPassant);
        var withoutEnPassant = Fen.Parse(fenWithoutEnPassant);

        await Assert.That(withEnPassant.HasLegalEnPassant).IsFalse();
        await Assert.That(withEnPassant.ZobristHash).IsEqualTo(withoutEnPassant.ZobristHash);
        await Assert.That(new Game(withEnPassant).TryGetLegalMove(
            Square.d5,
            Square.c6,
            PromotedPieceType.None,
            out _)).IsFalse();
    }

    [Test]
    public async Task FenParse_WhenEnPassantIsLegal_IncludesTargetInHash()
    {
        const string fenWithEnPassant = "7k/8/8/3pP3/8/8/8/7K w - d6 0 1";
        const string fenWithoutEnPassant = "7k/8/8/3pP3/8/8/8/7K w - - 0 1";

        var withEnPassant = Fen.Parse(fenWithEnPassant);
        var withoutEnPassant = Fen.Parse(fenWithoutEnPassant);

        await Assert.That(withEnPassant.HasLegalEnPassant).IsTrue();
        await Assert.That(withEnPassant.LegalEnPassantTarget).IsEqualTo(Square.d6);
        await Assert.That(withEnPassant.ZobristHash).IsNotEqualTo(withoutEnPassant.ZobristHash);
        await Assert.That(new Game(withEnPassant).TryGetLegalMove(
            Square.e5,
            Square.d6,
            PromotedPieceType.None,
            out _)).IsTrue();
    }

    [Test]
    public async Task PositionSetup_WhenEnPassantTargetIsSet_BuildsLegalEnPassantState()
    {
        var setup = Fen.Parse("7k/8/8/3pP3/8/8/8/7K w - - 0 1").ToSetup();

        setup.EnPassantTarget = Square.d6;
        var position = setup.Build();

        await Assert.That(position.HasLegalEnPassant).IsTrue();
        await Assert.That(position.LegalEnPassantTarget).IsEqualTo(Square.d6);
        await Assert.That(new Game(position).TryGetLegalMove(
            Square.e5,
            Square.d6,
            PromotedPieceType.None,
            out _)).IsTrue();
    }

    [Test]
    public async Task PositionSetup_WhenSideToMoveChanges_BuildsLegalEnPassantState()
    {
        var setup = Fen.Parse("7k/8/8/3pP3/8/8/8/7K b - - 0 1").ToSetup();
        setup.EnPassantTarget = Square.d6;

        setup.SideToMove = PlayerColor.White;
        var position = setup.Build();

        await Assert.That(position.HasLegalEnPassant).IsTrue();
        await Assert.That(position.LegalEnPassantTarget).IsEqualTo(Square.d6);
        await Assert.That(new Game(position).TryGetLegalMove(
            Square.e5,
            Square.d6,
            PromotedPieceType.None,
            out _)).IsTrue();
    }

    [Test]
    public async Task FenParse_WhenEnPassantCapturesCheckingPawn_IncludesTargetInHash()
    {
        const string fenWithEnPassant = "7k/8/8/3pP3/4K3/8/8/8 w - d6 0 1";
        const string fenWithoutEnPassant = "7k/8/8/3pP3/4K3/8/8/8 w - - 0 1";

        var withEnPassant = Fen.Parse(fenWithEnPassant);
        var withoutEnPassant = Fen.Parse(fenWithoutEnPassant);

        await Assert.That(withEnPassant.HasLegalEnPassant).IsTrue();
        await Assert.That(withEnPassant.ZobristHash).IsNotEqualTo(withoutEnPassant.ZobristHash);
        await Assert.That(new Game(withEnPassant).TryGetLegalMove(
            Square.e5,
            Square.d6,
            PromotedPieceType.None,
            out _)).IsTrue();
    }

    [Test]
    public async Task MakeMove_DoublePawnPushWithoutLegalEnPassant_UsesCanonicalHash()
    {
        var game = new Game();

        game.MakeUciMove("e2e4");
        var withoutEnPassant = Fen.Parse("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1");

        await Assert.That(game.Position.EnPassantTarget).IsEqualTo(Square.e3);
        await Assert.That(game.Position.HasLegalEnPassant).IsFalse();
        await Assert.That(game.Position.ZobristHash).IsEqualTo(withoutEnPassant.ZobristHash);
    }

    [Test]
    public async Task MakeMove_DoublePawnPushWithLegalEnPassant_UpdatesCanonicalTarget()
    {
        var game = new Game(Fen.Parse("7k/3p4/8/4P3/8/8/8/7K b - - 0 1"));

        game.MakeUciMove("d7d5");

        await Assert.That(game.Position.EnPassantTarget).IsEqualTo(Square.d6);
        await Assert.That(game.Position.HasLegalEnPassant).IsTrue();
        await Assert.That(game.Position.LegalEnPassantTarget).IsEqualTo(Square.d6);
        await Assert.That(game.Position.ZobristHash).IsEqualTo(Zobrist.ComputeHash(game.Position));
    }

    [Test]
    public async Task MakeMove_DoublePawnPushWithPinnedCandidate_ExcludesTargetFromHash()
    {
        var game = new Game(Fen.Parse("7k/5p2/8/r5PK/8/8/8/8 b - - 0 1"));

        game.MakeUciMove("f7f5");
        var withoutEnPassant = Fen.Parse("7k/8/8/r4pPK/8/8/8/8 w - - 0 2");

        await Assert.That(game.Position.EnPassantTarget).IsEqualTo(Square.f6);
        await Assert.That(game.Position.HasLegalEnPassant).IsFalse();
        await Assert.That(game.Position.ZobristHash).IsEqualTo(withoutEnPassant.ZobristHash);
    }

    [Test]
    public async Task UndoMove_WhenPreviousPositionHadLegalEnPassant_RestoresCanonicalState()
    {
        var game = new Game(Fen.Parse("7k/8/8/3pP3/8/8/8/7K w - d6 0 1"));
        var originalHash = game.Position.ZobristHash;

        game.MakeUciMove("e5d6");
        game.UndoMove();

        await Assert.That(game.Position.HasLegalEnPassant).IsTrue();
        await Assert.That(game.Position.LegalEnPassantTarget).IsEqualTo(Square.d6);
        await Assert.That(game.Position.ZobristHash).IsEqualTo(originalHash);
    }

    [Test]
    public async Task MakeNullMove_WhenPositionHasLegalEnPassant_UpdatesAndRestoresCanonicalHash()
    {
        var game = new Game(Fen.Parse("7k/8/8/3pP3/8/8/8/7K w - d6 0 1"));
        var originalHash = game.Position.ZobristHash;

        game.MakeNullMove();

        await Assert.That(game.Position.HasLegalEnPassant).IsFalse();
        await Assert.That(game.Position.ZobristHash).IsEqualTo(Zobrist.ComputeHash(game.Position));

        game.UndoMove();

        await Assert.That(game.Position.HasLegalEnPassant).IsTrue();
        await Assert.That(game.Position.ZobristHash).IsEqualTo(originalHash);
    }

    [Test]
    public async Task GetCurrentDrawClaims_WhenInitialRawEnPassantIsNotLegal_DetectsRepetition()
    {
        var game = new Game(Fen.Parse("4k1n1/8/8/8/4P3/8/8/4K1N1 b - e3 0 1"));

        for (var i = 0; i < 2; i++)
        {
            game.MakeUciMove("g8f6");
            game.MakeUciMove("g1f3");
            game.MakeUciMove("f6g8");
            game.MakeUciMove("f3g1");
        }

        await Assert.That(game.GetCurrentDrawClaims()).IsEqualTo(DrawClaim.ThreefoldRepetition);
    }
}
