using System.Reflection;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class PositionSetupTests
{
    [Test]
    public async Task CreateInitial_WhenBuilt_MatchesStartingPosition()
    {
        var position = PositionSetup.CreateInitial().Build();

        await Assert.That(Fen.Format(position)).IsEqualTo(Constants.StartingPosition);
    }

    [Test]
    public async Task ToSetup_WhenEdited_DoesNotMutateSourcePosition()
    {
        var position = new Position();
        var setup = position.ToSetup();

        setup.SetPiece(Square.e2, PieceType.None);
        setup.SetPiece(Square.e4, PieceType.WhitePawn);

        await Assert.That(position.PieceAt(Square.e2)).IsEqualTo(PieceType.WhitePawn);
        await Assert.That(position.PieceAt(Square.e4)).IsEqualTo(PieceType.None);
    }

    [Test]
    public async Task SetPiece_WhenSquareIsOccupied_ReplacesExistingPiece()
    {
        var setup = PositionSetup.CreateInitial();

        setup.SetPiece(Square.e2, PieceType.BlackQueen);

        await Assert.That(setup.PieceAt(Square.e2)).IsEqualTo(PieceType.BlackQueen);
        await Assert.That(setup.WhitePawns.Intersects(Square.e2)).IsFalse();
        await Assert.That(setup.BlackQueens.Intersects(Square.e2)).IsTrue();
    }

    [Test]
    public async Task Validate_WhenKingsAreMissing_ReturnsBothErrors()
    {
        var setup = PositionSetup.CreateEmpty();

        var errors = setup.Validate();

        await Assert.That(errors).IsEqualTo(
            PositionValidationError.MissingWhiteKing | PositionValidationError.MissingBlackKing);
    }

    [Test]
    public async Task Validate_WhenThereAreMultipleKings_ReturnsBothErrors()
    {
        var setup = CreateMinimalValidSetup();
        setup.WhiteKing |= Bitboard.Mask(Square.d1);
        setup.BlackKing |= Bitboard.Mask(Square.d8);

        var errors = setup.Validate();

        await Assert.That(errors).IsEqualTo(
            PositionValidationError.MultipleWhiteKings | PositionValidationError.MultipleBlackKings);
    }

    [Test]
    public async Task Validate_WhenPiecesOverlap_ReturnsOverlappingPieces()
    {
        var setup = CreateMinimalValidSetup();
        setup.WhiteQueens = Bitboard.Mask(Square.a1);
        setup.BlackQueens = Bitboard.Mask(Square.a1);

        var errors = setup.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.OverlappingPieces);
    }

    [Test]
    public async Task Validate_WhenPawnIsOnBackRank_ReturnsPawnsOnBackRank()
    {
        var setup = CreateMinimalValidSetup();
        setup.WhitePawns = Bitboard.Mask(Square.a8);
        setup.BlackPawns = Bitboard.Mask(Square.h1);

        var errors = setup.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.PawnsOnBackRank);
    }

    [Test]
    public async Task Validate_WhenMaterialNeedsTooManyPromotions_ReturnsInvalidPieceCounts()
    {
        var setup = Fen.ParseSetup("3k4/1Q4QQ/4Q3/2Q4Q/Q4Q2/2Q4Q/4Q3/KQ4QQ w - - 0 1");

        var errors = setup.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.InvalidPieceCounts);
    }

    [Test]
    public async Task TryBuild_WhenPositionHasTooManyLegalMoves_ReturnsCapacityError()
    {
        var setup = Fen.ParseSetup("R6R/3Q4/1Q4Q1/4Q3/2Q4Q/Q4Q2/3Q4/kBNN1KB1 w - - 0 1");

        var built = setup.TryBuild(out var position, out var errors);

        await Assert.That(built).IsFalse();
        await Assert.That(position).IsNull();
        await Assert.That(errors).IsEqualTo(PositionValidationError.TooManyLegalMoves);
    }

    [Test]
    public async Task Validate_WhenCastlingFlagIsUnknown_ReturnsInvalidCastlingRights()
    {
        var setup = CreateMinimalValidSetup();
        setup.CastlingRights = (CastlingRights)16;

        var errors = setup.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.InvalidCastlingRights);
    }

    [Test]
    public async Task Validate_WhenCastlingRookIsMissing_ReturnsInvalidCastlingRights()
    {
        var setup = CreateMinimalValidSetup();
        setup.CastlingRights = CastlingRights.WhiteKingside;

        var errors = setup.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.InvalidCastlingRights);
    }

    [Test]
    public async Task CreateEmpty_CastlingRooks_DefaultToTheStandardSquares()
    {
        var setup = PositionSetup.CreateEmpty();

        await Assert.That(setup.WhiteKingsideRook).IsEqualTo(Square.h1);
        await Assert.That(setup.WhiteQueensideRook).IsEqualTo(Square.a1);
        await Assert.That(setup.BlackKingsideRook).IsEqualTo(Square.h8);
        await Assert.That(setup.BlackQueensideRook).IsEqualTo(Square.a8);
    }

    [Test]
    public async Task Validate_WhenCastlingRookIsOffItsStandardSquare_ReturnsNone()
    {
        var setup = Fen.ParseSetup("4k3/8/8/8/8/8/8/4K1RR w K - 0 1");
        setup.WhiteKingsideRook = Square.g1;

        var errors = setup.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.None);
    }

    [Test]
    [Arguments("KingOffE1WithStandardRook", "4k3/8/8/8/8/8/8/3K3R w - - 0 1", CastlingRights.WhiteKingside, Square.h1)]
    [Arguments("RookNextToTheKing", "4k3/8/8/8/8/8/8/RK6 w - - 0 1", CastlingRights.WhiteQueenside, Square.a1)]
    [Arguments("InnerRookOfTwo", "4k3/8/8/8/8/8/8/RR2K3 w - - 0 1", CastlingRights.WhiteQueenside, Square.b1)]
    [Arguments("KingInTheACorner", "4k3/8/8/8/8/8/8/K6R w - - 0 1", CastlingRights.WhiteKingside, Square.h1)]
    [Arguments("KingInTheHCorner", "4k3/8/8/8/8/8/8/R6K w - - 0 1", CastlingRights.WhiteQueenside, Square.a1)]
    [Arguments("BlackKingside", "5kr1/8/8/8/8/8/8/4K3 w - - 0 1", CastlingRights.BlackKingside, Square.g8)]
    [Arguments("BlackQueenside", "1r4k1/8/8/8/8/8/8/4K3 b - - 0 1", CastlingRights.BlackQueenside, Square.b8)]
    public async Task Validate_WhenCastlingRookSharesTheBackRankWithItsKingOnTheSideOfItsRight_ReturnsNone(
        string _,
        string fen,
        CastlingRights right,
        Square rook)
    {
        var setup = Fen.ParseSetup(fen);
        SetCastlingRook(setup, right, rook);

        var errors = setup.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.None);
    }

    [Test]
    [Arguments("KingOffItsBackRank", "4k3/8/8/8/8/8/4K3/7R w - - 0 1", CastlingRights.WhiteKingside, Square.h1)]
    [Arguments("KingAndRookOffTheBackRank", "4k3/8/8/8/8/8/4K2R/8 w - - 0 1", CastlingRights.WhiteKingside, Square.h2)]
    [Arguments("KingOnTheEnemyBackRank", "4K2R/8/8/8/8/8/8/4k3 w - - 0 1", CastlingRights.WhiteKingside, Square.h8)]
    [Arguments("RookOnAnotherSquare", "4k3/8/8/8/8/8/8/4K2R w - - 0 1", CastlingRights.WhiteKingside, Square.g1)]
    [Arguments("RookOfTheOtherColor", "4k3/8/8/8/8/8/8/4K1r1 w - - 0 1", CastlingRights.WhiteKingside, Square.g1)]
    [Arguments("QueenOnTheRookSquare", "4k3/8/8/8/8/8/8/4K2Q w - - 0 1", CastlingRights.WhiteKingside, Square.h1)]
    [Arguments("RookOnAnotherRank", "4k3/8/8/8/8/8/7R/4K3 w - - 0 1", CastlingRights.WhiteKingside, Square.h2)]
    [Arguments("KingsideRookOnTheQueenside", "4k3/8/8/8/8/8/8/R3K3 w - - 0 1", CastlingRights.WhiteKingside, Square.a1)]
    [Arguments("QueensideRookOnTheKingside", "4k3/8/8/8/8/8/8/4K2R w - - 0 1", CastlingRights.WhiteQueenside, Square.h1)]
    [Arguments("RookSquareOffTheBoard", "4k3/8/8/8/8/8/8/4K2R w - - 0 1", CastlingRights.WhiteKingside, Square.None)]
    [Arguments("BlackKingOffItsBackRank", "7r/4k3/8/8/8/8/8/4K3 b - - 0 1", CastlingRights.BlackKingside, Square.h8)]
    [Arguments("BlackRookOnAnotherSquare", "4k2r/8/8/8/8/8/8/4K3 b - - 0 1", CastlingRights.BlackKingside, Square.g8)]
    [Arguments("BlackRookOnWhitesBackRank", "4k3/8/8/8/8/8/8/4K2r b - - 0 1", CastlingRights.BlackKingside, Square.h1)]
    [Arguments("BlackKingsideRookOnTheQueenside", "r3k3/8/8/8/8/8/8/4K3 b - - 0 1", CastlingRights.BlackKingside, Square.a8)]
    [Arguments("BlackQueensideRookOnTheKingside", "4k2r/8/8/8/8/8/8/4K3 b - - 0 1", CastlingRights.BlackQueenside, Square.h8)]
    public async Task Validate_WhenCastlingRightHasNoRookItsKingCanCastleWith_ReturnsInvalidCastlingRights(
        string _,
        string fen,
        CastlingRights right,
        Square rook)
    {
        var setup = Fen.ParseSetup(fen);
        SetCastlingRook(setup, right, rook);

        var errors = setup.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.InvalidCastlingRights);
    }

    [Test]
    public async Task Build_Chess960Setup_BuildsAPositionThatReportsItsCastlingRooks()
    {
        var setup = Fen.ParseSetup("1r4kr/pppppppp/8/8/8/8/PPPPPPPP/RK5R w - - 0 1");
        setup.CastlingRights = CastlingRights.WhiteKingside | CastlingRights.WhiteQueenside
            | CastlingRights.BlackKingside | CastlingRights.BlackQueenside;
        setup.WhiteQueensideRook = Square.a1;
        setup.WhiteKingsideRook = Square.h1;
        setup.BlackQueensideRook = Square.b8;
        setup.BlackKingsideRook = Square.h8;

        var position = setup.Build();

        await Assert.That((position.WhiteKingsideRook, position.WhiteQueensideRook, position.BlackKingsideRook, position.BlackQueensideRook))
            .IsEqualTo((Square.h1, Square.a1, Square.h8, Square.b8));
    }

    [Test]
    public async Task Build_WhenRookSquareOfAnAbsentRightIsNotStandard_BuildsTheSamePositionAsTheDefaultSetup()
    {
        const string fen = "4k3/8/8/8/8/8/8/R3K1RR w Q - 0 1";
        var setup = Fen.ParseSetup(fen);
        setup.WhiteKingsideRook = Square.None;
        setup.BlackKingsideRook = Square.g1;

        var position = setup.Build();

        await Assert.That(position.ZobristHash).IsEqualTo(Fen.Parse(fen).ZobristHash);
        await Assert.That(position.WhiteKingsideRook).IsEqualTo(Square.None);
        await Assert.That(position.WhiteQueensideRook).IsEqualTo(Square.a1);
    }

    [Test]
    public async Task ToSetup_WhenRightIsRestoredAfterTheKingMoved_BuildsWithTheStandardCastlingRook()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/8/8/8/4K2R w K - 0 1"));
        game.MakeUciMove("e1e2");
        game.MakeUciMove("e8e7");
        game.MakeUciMove("e2e1");
        game.MakeUciMove("e7e8");
        var setup = game.Position.ToSetup();

        setup.CastlingRights = CastlingRights.WhiteKingside;
        var position = setup.Build();

        await Assert.That(position.WhiteKingsideRook).IsEqualTo(Square.h1);
    }

    [Test]
    public async Task BuildUnchecked_OrthodoxSetupWithAKingOffItsStartSquare_AllocatesNoMoreThanTheStartingPosition()
    {
        var initial = PositionSetup.CreateInitial();
        var kingOffStart = Fen.ParseSetup("r3k2r/8/8/8/8/8/8/R2K3R w kq - 0 1");
        _ = initial.BuildUnchecked();
        _ = kingOffStart.BuildUnchecked();

        var initialBytes = MeasureBuildUnchecked(initial);
        var kingOffStartBytes = MeasureBuildUnchecked(kingOffStart);

        await Assert.That(kingOffStartBytes).IsEqualTo(initialBytes);
    }

    [Test]
    [Arguments("4k3/8/8/8/3p4/8/8/4K3 w - d3 0 1")]
    [Arguments("4k3/8/3N4/3p4/8/8/8/4K3 w - d6 0 1")]
    [Arguments("4k3/8/8/8/8/8/8/4K3 w - d6 0 1")]
    [Arguments("4k3/3N4/8/3p4/8/8/8/4K3 w - d6 0 1")]
    [Arguments("4k3/8/8/3p4/8/8/8/4K3 w - d6 1 1")]
    public async Task Validate_WhenEnPassantStateIsInvalid_ReturnsInvalidEnPassantTarget(string fen)
    {
        var setup = Fen.ParseSetup(fen);

        var errors = setup.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.InvalidEnPassantTarget);
    }

    [Test]
    public async Task Build_WhenRawEnPassantHasNoCandidate_PreservesRawTarget()
    {
        var setup = Fen.ParseSetup("4k3/8/8/8/4P3/8/8/4K3 b - e3 0 1");

        var position = setup.Build();

        await Assert.That(position.EnPassantTarget).IsEqualTo(Square.e3);
        await Assert.That(position.LegalEnPassantTarget).IsEqualTo(Square.None);
    }

    [Test]
    public async Task Build_WhenKingsAreAdjacent_DoesNotRequireLegalHistory()
    {
        var setup = Fen.ParseSetup("8/8/8/8/8/8/4k3/4K3 w - - 0 1");

        var position = setup.Build();

        await Assert.That(position.WhiteKing.Intersects(Square.e1)).IsTrue();
        await Assert.That(position.BlackKing.Intersects(Square.e2)).IsTrue();
    }

    [Test]
    public async Task Build_WhenNonMovingSideIsInCheck_DoesNotRequireLegalHistory()
    {
        var setup = Fen.ParseSetup("4k3/4R3/8/8/8/8/8/4K3 w - - 0 1");

        var position = setup.Build();

        await Assert.That(position.BlackKing.Intersects(Square.e8)).IsTrue();
    }

    [Test]
    public async Task Validate_WhenCountersAreInvalid_ReturnsBothErrors()
    {
        var setup = CreateMinimalValidSetup();
        setup.HalfmoveClock = -1;
        setup.FullmoveNumber = 0;

        var errors = setup.Validate();

        await Assert.That(errors).IsEqualTo(
            PositionValidationError.InvalidHalfmoveClock | PositionValidationError.InvalidFullmoveNumber);
    }

    [Test]
    public async Task TryBuild_WhenSetupIsInvalid_ReturnsErrorsWithoutPosition()
    {
        var setup = PositionSetup.CreateEmpty();

        var built = setup.TryBuild(out var position, out var errors);

        await Assert.That(built).IsFalse();
        await Assert.That(position).IsNull();
        await Assert.That(errors).IsEqualTo(
            PositionValidationError.MissingWhiteKing | PositionValidationError.MissingBlackKing);
    }

    [Test]
    public async Task Build_WhenSetupIsInvalid_ThrowsWithAllErrors()
    {
        var setup = PositionSetup.CreateEmpty();

        var exception = Assert.Throws<PositionValidationException>(() => setup.Build());

        await Assert.That(exception).IsNotNull();
        await Assert.That(exception!.Errors).IsEqualTo(
            PositionValidationError.MissingWhiteKing | PositionValidationError.MissingBlackKing);
    }

    [Test]
    public async Task Validate_WhenWarmed_DoesNotAllocate()
    {
        var setup = PositionSetup.CreateInitial();
        _ = setup.Validate();

        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            _ = setup.Validate();
        }
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;

        await Assert.That(allocated).IsEqualTo(0);
    }

    [Test]
    public async Task Position_PublicStateCannotBeMutatedDirectly()
    {
        var publicFields = typeof(Position).GetFields(BindingFlags.Public | BindingFlags.Instance);
        var publicSetters = typeof(Position)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.SetMethod?.IsPublic == true)
            .ToArray();
        var getPieceBitboard = typeof(Position).GetMethod(nameof(Position.GetPieceBitboard));

        await Assert.That(publicFields).IsEmpty();
        await Assert.That(publicSetters).IsEmpty();
        await Assert.That(getPieceBitboard).IsNotNull();
        await Assert.That(getPieceBitboard!.ReturnType.IsByRef).IsFalse();
    }

    private static long MeasureBuildUnchecked(PositionSetup setup)
    {
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        _ = setup.BuildUnchecked();
        return GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
    }

    private static void SetCastlingRook(PositionSetup setup, CastlingRights right, Square rook)
    {
        setup.CastlingRights = right;
        switch (right)
        {
            case CastlingRights.WhiteKingside: setup.WhiteKingsideRook = rook; break;
            case CastlingRights.WhiteQueenside: setup.WhiteQueensideRook = rook; break;
            case CastlingRights.BlackKingside: setup.BlackKingsideRook = rook; break;
            case CastlingRights.BlackQueenside: setup.BlackQueensideRook = rook; break;
        }
    }

    private static PositionSetup CreateMinimalValidSetup()
    {
        var setup = PositionSetup.CreateEmpty();
        setup.SetPiece(Square.e1, PieceType.WhiteKing);
        setup.SetPiece(Square.e8, PieceType.BlackKing);
        return setup;
    }
}
