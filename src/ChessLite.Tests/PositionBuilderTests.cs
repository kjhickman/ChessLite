using System.Reflection;
using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class PositionBuilderTests
{
    [Test]
    public async Task CreateInitial_WhenBuilt_MatchesStartingPosition()
    {
        var position = PositionBuilder.CreateInitial().Build();

        await Assert.That(Fen.Format(position)).IsEqualTo(Constants.StartingPosition);
    }

    [Test]
    public async Task ToBuilder_WhenEdited_DoesNotMutateSourcePosition()
    {
        var position = new Position();
        position.ToBuilder()
            .SetPiece(Square.e2, PieceType.None)
            .SetPiece(Square.e4, PieceType.WhitePawn);

        await Assert.That(position.PieceAt(Square.e2)).IsEqualTo(PieceType.WhitePawn);
        await Assert.That(position.PieceAt(Square.e4)).IsEqualTo(PieceType.None);
    }

    [Test]
    public async Task SetPiece_WhenSquareIsOccupied_ReplacesExistingPiece()
    {
        var builder = PositionBuilder.CreateInitial();

        builder.SetPiece(Square.e2, PieceType.BlackQueen);

        await Assert.That(builder.PieceAt(Square.e2)).IsEqualTo(PieceType.BlackQueen);
        await Assert.That(builder.WhitePawns.Intersects(Square.e2)).IsFalse();
        await Assert.That(builder.BlackQueens.Intersects(Square.e2)).IsTrue();
    }

    [Test]
    public async Task Validate_WhenKingsAreMissing_ReturnsBothErrors()
    {
        var builder = PositionBuilder.CreateEmpty();

        var errors = builder.Validate();

        await Assert.That(errors).IsEqualTo(
            PositionValidationError.MissingWhiteKing | PositionValidationError.MissingBlackKing);
    }

    [Test]
    public async Task Validate_WhenThereAreMultipleKings_ReturnsBothErrors()
    {
        var builder = CreateMinimalValidBuilder()
            .SetPiece(Square.d1, PieceType.WhiteKing)
            .SetPiece(Square.d8, PieceType.BlackKing);

        var errors = builder.Validate();

        await Assert.That(errors).IsEqualTo(
            PositionValidationError.MultipleWhiteKings | PositionValidationError.MultipleBlackKings);
    }

    [Test]
    public async Task Validate_WhenPiecesOverlap_ReturnsOverlappingPieces()
    {
        var builder = CreateMinimalValidBuilder()
            .SetPieceBitboard(PieceType.WhiteQueen, Bitboard.Mask(Square.a1))
            .SetPieceBitboard(PieceType.BlackQueen, Bitboard.Mask(Square.a1));

        var errors = builder.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.OverlappingPieces);
    }

    [Test]
    public async Task Validate_WhenPawnIsOnBackRank_ReturnsPawnsOnBackRank()
    {
        var builder = CreateMinimalValidBuilder()
            .SetPiece(Square.a8, PieceType.WhitePawn)
            .SetPiece(Square.h1, PieceType.BlackPawn);

        var errors = builder.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.PawnsOnBackRank);
    }

    [Test]
    public async Task Validate_WhenMaterialNeedsTooManyPromotions_ReturnsInvalidPieceCounts()
    {
        var builder = Fen.ParseBuilder("3k4/1Q4QQ/4Q3/2Q4Q/Q4Q2/2Q4Q/4Q3/KQ4QQ w - - 0 1");

        var errors = builder.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.InvalidPieceCounts);
    }

    [Test]
    public async Task TryBuild_WhenPositionHasTooManyLegalMoves_ReturnsCapacityError()
    {
        var builder = Fen.ParseBuilder("R6R/3Q4/1Q4Q1/4Q3/2Q4Q/Q4Q2/3Q4/kBNN1KB1 w - - 0 1");

        var built = builder.TryBuild(out var position, out var errors);

        await Assert.That(built).IsFalse();
        await Assert.That(position).IsNull();
        await Assert.That(errors).IsEqualTo(PositionValidationError.TooManyLegalMoves);
    }

    [Test]
    public async Task TryBuild_WhenPositionHasExactlyTheMostLegalMovesAllowed_Builds()
    {
        var builder = Fen.ParseBuilder("R6R/3Q4/1Q4Q1/4Q3/2Q4Q/Q4Q2/pp1Q4/kBNN1KB1 w - - 0 1");

        var built = builder.TryBuild(out var position, out var errors);

        await Assert.That(built).IsTrue();
        await Assert.That(errors).IsEqualTo(PositionValidationError.None);
        await Assert.That(position!.GetLegalMoves().Length).IsEqualTo(Move.MaxLegalMoves);
    }

    [Test]
    public async Task LegalMoveUpperBound_PerftPositionsAndTheirChildren_IsNeverBelowTheLegalMoveCount()
    {
        string[] extremes =
        [
            "R6R/3Q4/1Q4Q1/4Q3/2Q4Q/Q4Q2/pp1Q4/kBNN1KB1 w - - 0 1",
            "R6R/3Q4/1Q4Q1/4Q3/2Q4Q/Q4Q2/3Q4/kBNN1KB1 w - - 0 1",
            "r1r1r1r1/1P1P1P1P/8/1k6/8/8/8/7K w - - 0 1",
        ];
        var undercounted = new List<string>();
        var moves = new Move[MoveGeneration.MaxPseudoLegalMoves];
        foreach (var fen in extremes)
        {
            AddIfUndercounted(Fen.ParseBuilder(fen).BuildUnchecked(), undercounted);
        }

        foreach (var perftCase in PerftCase.All().Select(load => load()))
        {
            var game = new Game(Fen.Parse(perftCase.Fen));
            AddIfUndercounted(game.Position, undercounted);
            var count = game.Position.WriteLegalMoves(moves);
            foreach (var move in moves.AsSpan(0, count).ToArray())
            {
                game.MakeMoveUnchecked(move);
                AddIfUndercounted(game.Position, undercounted);
                game.UndoMove();
            }
        }

        await Assert.That(undercounted).IsEmpty();
    }

    [Test]
    public async Task Validate_WhenCastlingFlagIsUnknown_ReturnsInvalidCastlingRights()
    {
        var builder = CreateMinimalValidBuilder().SetCastlingRights((CastlingRights)16);

        var errors = builder.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.InvalidCastlingRights);
    }

    [Test]
    public async Task Validate_WhenCastlingRookIsMissing_ReturnsInvalidCastlingRights()
    {
        var builder = CreateMinimalValidBuilder().SetCastlingRights(CastlingRights.WhiteKingside);

        var errors = builder.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.InvalidCastlingRights);
    }

    [Test]
    public async Task CreateEmpty_CastlingRooks_DefaultToTheStandardSquares()
    {
        var builder = PositionBuilder.CreateEmpty();

        await Assert.That(builder.WhiteKingsideRook).IsEqualTo(Square.h1);
        await Assert.That(builder.WhiteQueensideRook).IsEqualTo(Square.a1);
        await Assert.That(builder.BlackKingsideRook).IsEqualTo(Square.h8);
        await Assert.That(builder.BlackQueensideRook).IsEqualTo(Square.a8);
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
        var builder = Fen.ParseBuilder(fen).SetCastlingRights(right).SetCastlingRook(right, rook);

        var errors = builder.Validate();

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
        var builder = Fen.ParseBuilder(fen).SetCastlingRights(right).SetCastlingRook(right, rook);

        var errors = builder.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.InvalidCastlingRights);
    }

    [Test]
    public async Task Build_WhenRookSquareOfAnAbsentRightIsNotStandard_BuildsTheSamePositionAsTheDefaultRookSquares()
    {
        const string fen = "4k3/8/8/8/8/8/8/R3K1RR w Q - 0 1";
        var builder = Fen.ParseBuilder(fen)
            .SetCastlingRook(CastlingRights.WhiteKingside, Square.None)
            .SetCastlingRook(CastlingRights.BlackKingside, Square.g1);

        var position = builder.Build();

        await Assert.That(position.ZobristHash).IsEqualTo(Fen.Parse(fen).ZobristHash);
        await Assert.That(position.WhiteKingsideRook).IsEqualTo(Square.None);
        await Assert.That(position.WhiteQueensideRook).IsEqualTo(Square.a1);
    }

    [Test]
    public async Task ToBuilder_WhenRightIsRestoredAfterTheKingMoved_BuildsWithTheStandardCastlingRook()
    {
        var game = new Game(Fen.Parse("4k3/8/8/8/8/8/8/4K2R w K - 0 1"));
        game.MakeUciMove("e1e2");
        game.MakeUciMove("e8e7");
        game.MakeUciMove("e2e1");
        game.MakeUciMove("e7e8");
        var builder = game.Position.ToBuilder();

        var position = builder.SetCastlingRights(CastlingRights.WhiteKingside).Build();

        await Assert.That(position.WhiteKingsideRook).IsEqualTo(Square.h1);
    }

    [Test]
    public async Task BuildUnchecked_OrthodoxSetupWithAKingOffItsStartSquare_AllocatesNoMoreThanTheStartingPosition()
    {
        var initial = PositionBuilder.CreateInitial();
        var kingOffStart = Fen.ParseBuilder("r3k2r/8/8/8/8/8/8/R2K3R w kq - 0 1");

        var initialBytesPerCall = Allocations.FewestBytesPerRun(callsPerRun: 1, () => _ = initial.BuildUnchecked());
        var initialBytes = Allocations.FewestBytesPerRun(callsPerRun: 1_000, () => _ = initial.BuildUnchecked());
        var kingOffStartBytes = Allocations.FewestBytesPerRun(callsPerRun: 1_000, () => _ = kingOffStart.BuildUnchecked());

        await Assert.That(initialBytes).IsEqualTo(initialBytesPerCall * 1_000);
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
        var builder = Fen.ParseBuilder(fen);

        var errors = builder.Validate();

        await Assert.That(errors).IsEqualTo(PositionValidationError.InvalidEnPassantTarget);
    }

    [Test]
    public async Task Build_WhenRawEnPassantHasNoCandidate_PreservesRawTarget()
    {
        var builder = Fen.ParseBuilder("4k3/8/8/8/4P3/8/8/4K3 b - e3 0 1");

        var position = builder.Build();

        await Assert.That(position.EnPassantTarget).IsEqualTo(Square.e3);
        await Assert.That(position.LegalEnPassantTarget).IsEqualTo(Square.None);
    }

    [Test]
    public async Task Build_WhenKingsAreAdjacent_DoesNotRequireLegalHistory()
    {
        var builder = Fen.ParseBuilder("8/8/8/8/8/8/4k3/4K3 w - - 0 1");

        var position = builder.Build();

        await Assert.That(position.WhiteKing.Intersects(Square.e1)).IsTrue();
        await Assert.That(position.BlackKing.Intersects(Square.e2)).IsTrue();
    }

    [Test]
    public async Task Build_WhenNonMovingSideIsInCheck_DoesNotRequireLegalHistory()
    {
        var builder = Fen.ParseBuilder("4k3/4R3/8/8/8/8/8/4K3 w - - 0 1");

        var position = builder.Build();

        await Assert.That(position.BlackKing.Intersects(Square.e8)).IsTrue();
    }

    [Test]
    public async Task Validate_WhenCountersAreInvalid_ReturnsBothErrors()
    {
        var builder = CreateMinimalValidBuilder().SetHalfmoveClock(-1).SetFullmoveNumber(0);

        var errors = builder.Validate();

        await Assert.That(errors).IsEqualTo(
            PositionValidationError.InvalidHalfmoveClock | PositionValidationError.InvalidFullmoveNumber);
    }

    [Test]
    public async Task TryBuild_WhenBuilderIsInvalid_ReturnsErrorsWithoutPosition()
    {
        var builder = PositionBuilder.CreateEmpty();

        var built = builder.TryBuild(out var position, out var errors);

        await Assert.That(built).IsFalse();
        await Assert.That(position).IsNull();
        await Assert.That(errors).IsEqualTo(
            PositionValidationError.MissingWhiteKing | PositionValidationError.MissingBlackKing);
    }

    [Test]
    public async Task Build_WhenBuilderIsInvalid_ThrowsWithAllErrors()
    {
        var builder = PositionBuilder.CreateEmpty();

        var exception = Assert.Throws<PositionValidationException>(() => builder.Build());

        await Assert.That(exception).IsNotNull();
        await Assert.That(exception!.Errors).IsEqualTo(
            PositionValidationError.MissingWhiteKing | PositionValidationError.MissingBlackKing);
    }

    [Test]
    public async Task Validate_WhenWarmed_DoesNotAllocate()
    {
        var builder = PositionBuilder.CreateInitial();

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1_000, () => _ = builder.Validate());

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

    [Test]
    [Arguments(PieceType.None)]
    [Arguments((PieceType)13)]
    public async Task SetPieceBitboard_WhenPieceTypeIsNotAPiece_ThrowsAndKeepsTheBoard(PieceType pieceType)
    {
        var builder = PositionBuilder.CreateInitial();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => builder.SetPieceBitboard(pieceType, Bitboard.Mask(Square.e4)));

        await Assert.That(exception.ParamName).IsEqualTo("pieceType");
        await Assert.That(Fen.Format(builder.Build())).IsEqualTo(Constants.StartingPosition);
    }

    [Test]
    [Arguments(CastlingRights.None)]
    [Arguments(CastlingRights.WhiteKingside | CastlingRights.WhiteQueenside)]
    [Arguments((CastlingRights)16)]
    public async Task SetCastlingRook_WhenRightIsNotExactlyOneRight_ThrowsAndKeepsTheRookSquares(CastlingRights right)
    {
        var builder = PositionBuilder.CreateEmpty();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => builder.SetCastlingRook(right, Square.b1));

        await Assert.That(exception.ParamName).IsEqualTo("right");
        await Assert.That((builder.WhiteKingsideRook, builder.WhiteQueensideRook, builder.BlackKingsideRook, builder.BlackQueensideRook))
            .IsEqualTo((Square.h1, Square.a1, Square.h8, Square.a8));
    }

    private static void AddIfUndercounted(Position position, List<string> undercounted)
    {
        var fen = Fen.Format(position);
        FenParser.TryParseSetup(fen, out var setup);
        var legalMoves = new Move[MoveGeneration.MaxPseudoLegalMoves];
        if (position.WriteLegalMoves(legalMoves) > setup.LegalMoveUpperBound())
        {
            undercounted.Add(fen);
        }
    }

    private static PositionBuilder CreateMinimalValidBuilder()
    {
        return PositionBuilder.CreateEmpty()
            .SetPiece(Square.e1, PieceType.WhiteKing)
            .SetPiece(Square.e8, PieceType.BlackKing);
    }
}
