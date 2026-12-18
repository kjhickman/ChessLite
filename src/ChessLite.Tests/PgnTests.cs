using ChessLite.Parsing;
using TUnit.Assertions.Enums;

namespace ChessLite.Tests;

public class PgnTests
{
    private const string UnknownRosterTags =
        "[Event \"?\"]\n[Site \"?\"]\n[Date \"????.??.??\"]\n[Round \"?\"]\n[White \"?\"]\n[Black \"?\"]\n";

    [Test]
    public async Task TryParse_ValidPgn_ExposesRecordWithoutNullCheck()
    {
        if (!Pgn.TryParse("1. e4 e5 *", out var record))
        {
            throw new InvalidOperationException("Expected the PGN to parse.");
        }

        await Assert.That(record.Mainline.Count).IsEqualTo(2);
    }

    [Test]
    public async Task Parse_Mainline_ReturnsRecordWithInitialAndFinalPositions()
    {
        const string pgn = "1. e4 e5 2. Nf3 Nc6 *";

        var record = Pgn.Parse(pgn);

        await Assert.That(Fen.Format(record.InitialPosition)).IsEqualTo(Constants.StartingPosition);
        await Assert.That(Fen.Format(record.FinalPosition)).IsEqualTo("r1bqkbnr/pppp1ppp/2n5/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 2 3");
        await Assert.That(record.Mainline.Count).IsEqualTo(4);
        await Assert.That(Fen.Format(record.CreateGame())).IsEqualTo(Fen.Format(record.FinalPosition));
    }

    [Test]
    public async Task Parse_AfterEarlierRecordIsPlayedOnAndFormatted_StartsFromStandardPosition()
    {
        var earlier = Pgn.Parse("1. d4 d5 *");
        var game = earlier.CreateGame();
        game.MakeSanMove("c4");
        _ = Pgn.Format(earlier);

        var record = Pgn.Parse("1. e4 e5 2. Nf3 Nc6 *");

        await Assert.That(Fen.Format(earlier.InitialPosition)).IsEqualTo(Constants.StartingPosition);
        await Assert.That(Fen.Format(record.InitialPosition)).IsEqualTo(Constants.StartingPosition);
        await Assert.That(Fen.Format(record.FinalPosition))
            .IsEqualTo("r1bqkbnr/pppp1ppp/2n5/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 2 3");
    }

    [Test]
    public async Task Parse_GameOfOverAThousandPliesThenShortGame_KeepsEveryMoveAndComment()
    {
        var pgn = string.Concat(Enumerable.Range(0, 275).Select(i => $"{2 * i + 1}. Nf3 {{w{i}}} Nf6 {{b{i}}} {2 * i + 2}. Ng1 Ng8 ")) + "*";

        var record = Pgn.Parse(pgn);
        var next = Pgn.Parse("1. e4 {short} e5 *");

        await Assert.That(record.Mainline.Count).IsEqualTo(1100);
        await Assert.That(record.Comments[1096]).IsEqualTo("w274");
        await Assert.That(record.Comments[1097]).IsEqualTo("b274");
        await Assert.That(record.Comments[1098]).IsNull();
        await Assert.That(Fen.Format(record.FinalPosition))
            .IsEqualTo("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 1100 551");
        await Assert.That(next.Comments).IsEquivalentTo(new string?[] { "short", null }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_IgnoresAnnotationsAndComments()
    {
        const string pgn = "1. e4! {comment} (1. d4 d5) e5 $1 2. Nf3?! Nc6 1/2-1/2";

        var record = Pgn.Parse(pgn);

        await Assert.That(Fen.Format(record.FinalPosition)).IsEqualTo("r1bqkbnr/pppp1ppp/2n5/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 2 3");
    }

    [Test]
    public async Task Parse_WithAttachedNag_IgnoresNag()
    {
        var record = Pgn.Parse("1. e4$1 e5 *");

        await Assert.That(record.Mainline.Count).IsEqualTo(2);
    }

    [Test]
    public async Task Parse_WithFenTag_UsesCustomPosition()
    {
        const string pgn = "[FEN \"8/8/8/8/8/8/4K3/7k w - - 0 1\"]\n\n1. Kf2 *";

        var record = Pgn.Parse(pgn);

        await Assert.That(Fen.Format(record.FinalPosition)).IsEqualTo("8/8/8/8/8/8/5K2/7k b - - 1 1");
        await Assert.That(record.Mainline.Count).IsEqualTo(1);
        await Assert.That(record.Headers["SetUp"]).IsEqualTo("1");
        await Assert.That(record.Headers["FEN"]).IsEqualTo("8/8/8/8/8/8/4K3/7k w - - 0 1");
    }

    [Test]
    [Arguments(Constants.StartingPosition, false)]
    [Arguments("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBN1 w Qkq - 0 1", true)]
    [Arguments("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR b KQkq - 0 1", true)]
    [Arguments("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w Kkq - 0 1", true)]
    [Arguments("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 1 1", true)]
    [Arguments("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 2", true)]
    public async Task Parse_FenTag_KeepsSetUpAndFenUnlessItIsTheStartingPosition(string fen, bool kept)
    {
        var record = Pgn.Parse($"[FEN \"{fen}\"]\n\n*");

        await Assert.That(record.Headers.ContainsKey("SetUp")).IsEqualTo(kept);
        await Assert.That(record.Headers.ContainsKey("FEN")).IsEqualTo(kept);
    }

    [Test]
    public async Task TryParse_WhenMovetextIsInvalid_ReturnsFalseAndNull()
    {
        var success = Pgn.TryParse("1. d4 d5 2. Qz4", out var record);

        await Assert.That(success).IsFalse();
        await Assert.That(record).IsNull();
    }

    [Test]
    public async Task Parse_WhenVariantTagProvided_Throws()
    {
        const string pgn = "[Variant \"Crazyhouse\"]\n\n1. e4 e5";

        var exception = Assert.Throws<FormatException>(() => Pgn.Parse(pgn));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task Parse_WithHeadersAndRecordedResult_PreservesMetadata()
    {
        const string pgn = """
            [Event "Casual Game"]
            [ECO "C20"]
            [Result "1-0"]

            1. e4 e5 1-0
            """;

        var record = Pgn.Parse(pgn);

        await Assert.That(record.Headers["Event"]).IsEqualTo("Casual Game");
        await Assert.That(record.Headers["ECO"]).IsEqualTo("C20");
        await Assert.That(record.Headers["Result"]).IsEqualTo("1-0");
        await Assert.That(record.Result).IsEqualTo(PgnResult.WhiteWins);
        await Assert.That(record.CreateGame().GetOutcome()).IsNull();
    }

    [Test]
    public async Task Parse_HeaderWithEscapesAndBracket_RoundTripsValue()
    {
        const string pgn = """
            [Event "A \\ path with \"quote\" and ] bracket"]

            *
            """;

        var record = Pgn.Parse(pgn);
        var formatted = Pgn.Format(record);
        var reparsed = Pgn.Parse(formatted);

        await Assert.That(record.Headers["Event"]).IsEqualTo("A \\ path with \"quote\" and ] bracket");
        await Assert.That(reparsed.Headers["Event"]).IsEqualTo(record.Headers["Event"]);
    }

    [Test]
    public async Task Parse_WhenMoveIsInvalid_Throws()
    {
        const string pgn = "1. Qz4";

        var exception = Assert.Throws<FormatException>(() => Pgn.Parse(pgn));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task Parse_WhenResultHeaderDoesNotMatchMovetext_Throws()
    {
        const string pgn = "[Result \"1-0\"]\n\n1. e4 e5 0-1";

        var exception = Assert.Throws<FormatException>(() => Pgn.Parse(pgn));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task Parse_WhenMovetextContinuesAfterResult_Throws()
    {
        const string pgn = "1. e4 1-0 1... e5";

        var exception = Assert.Throws<FormatException>(() => Pgn.Parse(pgn));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task Parse_WhenCommentAfterResultIsUnterminated_Throws()
    {
        const string pgn = "1. e4 * {unterminated";

        var exception = Assert.Throws<FormatException>(() => Pgn.Parse(pgn));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task Parse_WithCommentsAfterResult_AllowsTrailingComments()
    {
        const string pgn = "1. e4 * {source comment}\n; line comment";

        var record = Pgn.Parse(pgn);

        await Assert.That(record.Mainline.Count).IsEqualTo(1);
        await Assert.That(record.Result).IsEqualTo(PgnResult.Unknown);
    }

    [Test]
    public async Task Parse_WithStandardVariant_PreservesHeader()
    {
        const string pgn = "[Variant \"Standard\"]\n\n*";

        var record = Pgn.Parse(pgn);

        await Assert.That(record.Headers["Variant"]).IsEqualTo("Standard");
    }

    [Test]
    [Arguments("Chess960")]
    [Arguments("chess960")]
    [Arguments("Fischerandom")]
    [Arguments("fischerandom")]
    public async Task Parse_WithChess960Variant_PreservesHeader(string variant)
    {
        var pgn = $"[Variant \"{variant}\"]\n\n1. e4 *";

        var record = Pgn.Parse(pgn);

        await Assert.That(record.Headers["Variant"]).IsEqualTo(variant);
        await Assert.That(record.Mainline.Count).IsEqualTo(1);
    }

    [Test]
    [Arguments(Constants.StartingPosition, "Chess960")]
    [Arguments("rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1", "Fischerandom")]
    public async Task FromGame_WithVariantHeader_KeepsTheCallersVariant(string fen, string variant)
    {
        var headers = new[] { new KeyValuePair<string, string>("Variant", variant) };

        var record = Pgn.FromGame(new Game(Fen.Parse(fen)), headers: headers);

        await Assert.That(record.Headers["Variant"]).IsEqualTo(variant);
    }

    [Test]
    public async Task FromGame_Chess960CastlingRights_TagsTheVariantAndRoundTrips()
    {
        var game = new Game(Fen.Parse("rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1"));
        game.MakeSanMove("O-O-O");
        game.MakeSanMove("O-O");

        var formatted = Pgn.Format(Pgn.FromGame(game));
        var reparsed = Pgn.Parse(formatted);

        await Assert.That(formatted).IsEqualTo("""
            [Event "?"]
            [Site "?"]
            [Date "????.??.??"]
            [Round "?"]
            [White "?"]
            [Black "?"]
            [Result "*"]
            [FEN "rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w KQkq - 0 1"]
            [SetUp "1"]
            [Variant "Chess960"]

            1. O-O-O O-O *

            """);
        await Assert.That(reparsed.Headers["Variant"]).IsEqualTo("Chess960");
        await Assert.That(reparsed.Mainline).IsEquivalentTo(game.GetMoveHistory(), CollectionOrdering.Matching);
        await Assert.That(reparsed.FinalPosition.ZobristHash).IsEqualTo(game.Position.ZobristHash);
    }

    [Test]
    [Arguments(Constants.StartingPosition)]
    [Arguments("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1")]
    [Arguments("rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w - - 0 1")]
    public async Task FromGame_CastlingRightsWithOrthodoxGeometryOrNone_WritesNoVariant(string fen)
    {
        var record = Pgn.FromGame(new Game(Fen.Parse(fen)));

        await Assert.That(record.Headers.ContainsKey("Variant")).IsFalse();
    }

    [Test]
    public async Task FromGame_StartAfterEveryChess960RightWasLost_WritesNoVariant()
    {
        var played = new Game(Fen.Parse("r3k2r/8/8/8/8/8/8/R3K1R1 w GAha - 0 1"));
        played.MakeUciMove("g1g2");

        var record = Pgn.FromGame(new Game(played.Position));

        await Assert.That(record.Headers.ContainsKey("Variant")).IsFalse();
    }

    [Test]
    public async Task Format_Chess960GameWithCastles_RoundTripsRecord()
    {
        const string input = """
            [Event "Chess960 casual"]
            [Result "*"]
            [Variant "Chess960"]
            [SetUp "1"]
            [FEN "rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w HAha - 0 1"]

            1. O-O-O O-O 2. Kb1 Kh8 *
            """;
        var record = Pgn.Parse(input);

        var formatted = Pgn.Format(record);
        var reparsed = Pgn.Parse(formatted);

        await Assert.That(record.Mainline[0]).IsEqualTo(Move.CreateCastle(Square.b1, Square.a1));
        await Assert.That(record.Mainline[1]).IsEqualTo(Move.CreateCastle(Square.b8, Square.h8));
        await Assert.That(Fen.Format(record.FinalPosition)).IsEqualTo("r4r1k/pppppppp/8/8/8/8/PPPPPPPP/1K1R3R w - - 4 3");
        await Assert.That(formatted).IsEqualTo("""
            [Event "Chess960 casual"]
            [Site "?"]
            [Date "????.??.??"]
            [Round "?"]
            [White "?"]
            [Black "?"]
            [Result "*"]
            [FEN "rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w KQkq - 0 1"]
            [SetUp "1"]
            [Variant "Chess960"]

            1. O-O-O O-O 2. Kb1 Kh8 *

            """);
        await Assert.That(reparsed.Mainline).IsEquivalentTo(record.Mainline, CollectionOrdering.Matching);
        await Assert.That(reparsed.FinalPosition.ZobristHash).IsEqualTo(record.FinalPosition.ZobristHash);
    }

    [Test]
    public async Task Parse_WhenHeaderNameContainsInvalidCharacter_Throws()
    {
        const string pgn = "[Bad-Name \"value\"]\n\n*";

        var exception = Assert.Throws<FormatException>(() => Pgn.Parse(pgn));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task Format_NewGame_WritesSevenTagRosterWithUnknownValues()
    {
        var pgn = Pgn.Format(Pgn.FromGame(new Game()));

        await Assert.That(pgn).IsEqualTo("""
            [Event "?"]
            [Site "?"]
            [Date "????.??.??"]
            [Round "?"]
            [White "?"]
            [Black "?"]
            [Result "*"]

            *

            """);
    }

    [Test]
    public async Task Format_RecordWithSomeRosterTags_WritesTheirValuesInRosterOrder()
    {
        var headers = new Dictionary<string, string>
        {
            ["Black"] = "Bea",
            ["ECO"] = "C20",
            ["Date"] = "2026.12.11",
            ["White"] = "Ann",
        };

        var pgn = Pgn.Format(Pgn.FromGame(new Game(), headers: headers));

        await Assert.That(pgn).IsEqualTo("""
            [Event "?"]
            [Site "?"]
            [Date "2026.12.11"]
            [Round "?"]
            [White "Ann"]
            [Black "Bea"]
            [Result "*"]
            [ECO "C20"]

            *

            """);
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Format_ShuffledTags_WritesRosterThenSupplementalTagsInAsciiOrder(bool parseInput)
    {
        const string fen = "8/8/8/8/8/8/4K3/7k b - - 0 17";
        var headers = new Dictionary<string, string>
        {
            ["WhiteElo"] = "2000",
            ["Black"] = "Bea",
            ["Variant"] = "Standard",
            ["Event"] = "Example",
            ["event"] = "Separate tag",
            ["Site"] = "?",
            ["ECO"] = "C20",
            ["Round"] = "2",
            ["Annotator"] = "Reader",
            ["White"] = "Ann",
            ["Date"] = "2026.12.11",
            ["Result"] = "1-0",
        };

        PgnRecord record;
        if (parseInput)
        {
            var tagPairs = string.Join('\n', headers.Select(tag => $"[{tag.Key} \"{tag.Value}\"]"));
            record = Pgn.Parse($"{tagPairs}\n[FEN \"{fen}\"]\n\n17... Kg1 {{book}} 1-0");
        }
        else
        {
            var game = new Game(Fen.Parse(fen));
            game.MakeSanMove("Kg1");
            record = Pgn.FromGame(game, PgnResult.WhiteWins, headers, ["book"]);
        }

        var formatted = Pgn.Format(record);
        var reparsed = Pgn.Parse(formatted);

        await Assert.That(formatted.Split("\n\n", 2)[0]).IsEqualTo($"""
            [Event "Example"]
            [Site "?"]
            [Date "2026.12.11"]
            [Round "2"]
            [White "Ann"]
            [Black "Bea"]
            [Result "1-0"]
            [Annotator "Reader"]
            [ECO "C20"]
            [FEN "{fen}"]
            [SetUp "1"]
            [Variant "Standard"]
            [WhiteElo "2000"]
            [event "Separate tag"]
            """);
        await Assert.That(reparsed.Mainline).IsEquivalentTo(record.Mainline, CollectionOrdering.Matching);
        await Assert.That(reparsed.Headers.ToArray()).IsEquivalentTo(record.Headers);
        await Assert.That(reparsed.Result).IsEqualTo(record.Result);
        await Assert.That(reparsed.Comments).IsEquivalentTo(record.Comments, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Format_ParsedRecordMissingRosterTags_LeavesHeadersAsParsed()
    {
        var record = Pgn.Parse("[White \"Ann\"]\n\n1. e4 *");

        var pgn = Pgn.Format(record);

        await Assert.That(pgn).StartsWith("[Event \"?\"]\n");
        await Assert.That(record.Headers.Keys).IsEquivalentTo(["White", "Result"]);
    }

    [Test]
    public async Task Format_Mainline_FormatsMovetextWithResult()
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        game.MakeUciMove("e7e5");
        game.MakeUciMove("g1f3");
        game.MakeUciMove("b8c6");

        var pgn = Pgn.Format(Pgn.FromGame(game));

        await Assert.That(pgn).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. e4 e5 2. Nf3 Nc6 *\n");
    }

    [Test]
    public async Task Format_CustomFenWithBlackToMove_RoundTripsRecord()
    {
        const string input = """
            [FEN "8/8/8/8/8/8/4K3/7k b - - 0 17"]
            [Result "*"]

            17... Kg1 *
            """;
        var record = Pgn.Parse(input);

        var formatted = Pgn.Format(record);
        var reparsed = Pgn.Parse(formatted);

        await Assert.That(formatted).IsEqualTo("""
            [Event "?"]
            [Site "?"]
            [Date "????.??.??"]
            [Round "?"]
            [White "?"]
            [Black "?"]
            [Result "*"]
            [FEN "8/8/8/8/8/8/4K3/7k b - - 0 17"]
            [SetUp "1"]

            17... Kg1 *

            """);
        await Assert.That(Fen.Format(reparsed.InitialPosition)).IsEqualTo(Fen.Format(record.InitialPosition));
        await Assert.That(Fen.Format(reparsed.FinalPosition)).IsEqualTo(Fen.Format(record.FinalPosition));
        await Assert.That(reparsed.Mainline).IsEquivalentTo(record.Mainline);
    }

    [Test]
    public async Task FromGame_CustomStart_CreatesIndependentRecord()
    {
        const string initialFen = "8/8/8/8/8/8/4K3/7k b - - 0 17";
        var game = new Game(Fen.Parse(initialFen));
        game.MakeSanMove("Kg1");

        var record = Pgn.FromGame(
            game,
            PgnResult.WhiteWins,
            [new KeyValuePair<string, string>("Event", "Example")]);
        game.UndoMove();

        await Assert.That(Fen.Format(record.InitialPosition)).IsEqualTo(initialFen);
        await Assert.That(Fen.Format(record.FinalPosition)).IsEqualTo("8/8/8/8/8/8/4K3/6k1 w - - 1 18");
        await Assert.That(record.Mainline.Count).IsEqualTo(1);
        await Assert.That(record.Headers["Event"]).IsEqualTo("Example");
        await Assert.That(record.Headers["SetUp"]).IsEqualTo("1");
        await Assert.That(record.Headers["FEN"]).IsEqualTo(initialFen);
        await Assert.That(record.Headers["Result"]).IsEqualTo("1-0");
        await Assert.That(record.Result).IsEqualTo(PgnResult.WhiteWins);
    }

    [Test]
    public async Task FromGame_CalledAgainForAnotherGame_KeepsTheFirstRecordsInitialPosition()
    {
        const string initialFen = "8/8/8/8/8/8/4K3/7k b - - 0 17";
        var game = new Game(Fen.Parse(initialFen));
        game.MakeSanMove("Kg1");
        var record = Pgn.FromGame(game);
        var other = new Game(Fen.Parse("4k3/8/8/8/8/8/8/4K2R w K - 0 1"));
        other.MakeSanMove("O-O");

        _ = Pgn.FromGame(other);

        await Assert.That(Fen.Format(record.InitialPosition)).IsEqualTo(initialFen);
    }

    [Test]
    public async Task FromGame_WhenHistoryContainsNullMove_Throws()
    {
        var game = new Game();
        game.MakeNullMove();

        var exception = Assert.Throws<ArgumentException>(() => Pgn.FromGame(game));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task FromGame_WhenUnsupportedVariantHeaderProvided_Throws()
    {
        var game = new Game();
        var headers = new[] { new KeyValuePair<string, string>("Variant", "Crazyhouse") };

        var exception = Assert.Throws<ArgumentException>(() => Pgn.FromGame(game, headers: headers));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task FromGame_WhenResultIsUndefined_Throws()
    {
        var game = new Game();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => Pgn.FromGame(game, (PgnResult)99));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task FromGame_WhenHeaderNameContainsInvalidCharacter_Throws()
    {
        var game = new Game();
        var headers = new[] { new KeyValuePair<string, string>("Bad Name", "value") };

        var exception = Assert.Throws<ArgumentException>(() => Pgn.FromGame(game, headers: headers));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task FromGame_WhenHeaderValueContainsControlCharacter_Throws()
    {
        var game = new Game();
        var headers = new[] { new KeyValuePair<string, string>("Event", "First line\nSecond line") };

        var exception = Assert.Throws<ArgumentException>(() => Pgn.FromGame(game, headers: headers));

        await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task Format_Checkmate_AppendsHashAndResult()
    {
        var game = new Game();
        game.MakeUciMove("f2f3");
        game.MakeUciMove("e7e5");
        game.MakeUciMove("g2g4");
        game.MakeUciMove("d8h4");

        var pgn = Pgn.Format(Pgn.FromGame(game));

        await Assert.That(pgn).IsEqualTo(UnknownRosterTags + "[Result \"0-1\"]\n\n1. f3 e5 2. g4 Qh4# 0-1\n");
    }

    [Test]
    public async Task Format_WhenFiftyMoveDrawIsClaimable_WritesOngoingResult()
    {
        var game = new Game(Fen.Parse("4k2r/8/8/8/8/8/8/R3K3 w - - 100 51"));

        var pgn = Pgn.Format(Pgn.FromGame(game));

        await Assert.That(pgn).IsEqualTo("""
            [Event "?"]
            [Site "?"]
            [Date "????.??.??"]
            [Round "?"]
            [White "?"]
            [Black "?"]
            [Result "*"]
            [FEN "4k2r/8/8/8/8/8/8/R3K3 w - - 100 51"]
            [SetUp "1"]

            *

            """);
    }

    [Test]
    public async Task Format_WhenSeventyFiveMoveDrawIsAutomatic_WritesDrawResult()
    {
        var game = new Game(Fen.Parse("4k2r/8/8/8/8/8/8/R3K3 w - - 150 76"));

        var pgn = Pgn.Format(Pgn.FromGame(game));

        await Assert.That(pgn).IsEqualTo("""
            [Event "?"]
            [Site "?"]
            [Date "????.??.??"]
            [Round "?"]
            [White "?"]
            [Black "?"]
            [Result "1/2-1/2"]
            [FEN "4k2r/8/8/8/8/8/8/R3K3 w - - 150 76"]
            [SetUp "1"]

            1/2-1/2

            """);
    }

    [Test]
    public async Task Format_Castling_UsesCastleNotation()
    {
        var game = new Game();
        game.MakeUciMove("g1f3");
        game.MakeUciMove("g8f6");
        game.MakeUciMove("g2g3");
        game.MakeUciMove("g7g6");
        game.MakeUciMove("f1g2");
        game.MakeUciMove("f8g7");
        game.MakeUciMove("e1g1");

        var pgn = Pgn.Format(Pgn.FromGame(game));

        await Assert.That(pgn).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. Nf3 Nf6 2. g3 g6 3. Bg2 Bg7 4. O-O *\n");
    }

    [Test]
    public async Task Format_EnPassant_UsesCaptureNotation()
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        game.MakeUciMove("a7a6");
        game.MakeUciMove("e4e5");
        game.MakeUciMove("d7d5");
        game.MakeUciMove("e5d6");

        var pgn = Pgn.Format(Pgn.FromGame(game));

        await Assert.That(pgn).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. e4 a6 2. e5 d5 3. exd6 *\n");
    }

    [Test]
    public async Task Format_Promotion_UsesPromotionSuffix()
    {
        var game = new Game();
        game.MakeUciMove("a2a4");
        game.MakeUciMove("h7h5");
        game.MakeUciMove("a4a5");
        game.MakeUciMove("h5h4");
        game.MakeUciMove("a5a6");
        game.MakeUciMove("h4h3");
        game.MakeUciMove("a6b7");
        game.MakeUciMove("h3g2");
        game.MakeUciMove("b7a8q");

        var pgn = Pgn.Format(Pgn.FromGame(game));

        await Assert.That(pgn).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. a4 h5 2. a5 h4 3. a6 h3 4. axb7 hxg2 5. bxa8=Q *\n");
    }

    [Test]
    public async Task Format_Check_UsesPlusSuffix()
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        game.MakeUciMove("e7e5");
        game.MakeUciMove("d1h5");
        game.MakeUciMove("b8c6");
        game.MakeUciMove("h5f7");

        var pgn = Pgn.Format(Pgn.FromGame(game));

        await Assert.That(pgn).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. e4 e5 2. Qh5 Nc6 3. Qxf7+ *\n");
    }

    [Test]
    [Arguments("8/8/8/3k4/8/8/4P3/K7 w - - 0 1", "e2e4", "e4+")]
    [Arguments("8/8/8/R2Pp2k/8/8/8/7K w - e6 0 1", "d5e6", "dxe6+")]
    [Arguments("5k2/8/8/8/8/8/8/R3K2R w KQ - 0 1", "e1g1", "O-O+")]
    [Arguments("4k3/P7/8/8/8/8/8/7K w - - 0 1", "a7a8q", "a8=Q+")]
    public async Task Format_CheckingMove_UsesPlusInSanAndPgn(string fen, string uci, string expectedSan)
    {
        var game = new Game(Fen.Parse(fen));
        var move = game.Position.GetLegalMoves().Single(move => move.ToString() == uci);
        var san = San.Format(game.Position, move);
        game.MakeMoveUnchecked(move);
        var pgn = Pgn.Format(Pgn.FromGame(game));

        await Assert.That(san).IsEqualTo(expectedSan);
        await Assert.That(pgn).IsEqualTo(UnknownRosterTags + $"[Result \"*\"]\n[FEN \"{fen}\"]\n[SetUp \"1\"]\n\n1. {expectedSan} *\n");
    }

    [Test]
    public async Task Format_DisambiguatesSameTargetRookMove()
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        game.MakeUciMove("e7e5");
        game.MakeUciMove("g1f3");
        game.MakeUciMove("g8f6");
        game.MakeUciMove("f1c4");
        game.MakeUciMove("f8c5");
        game.MakeUciMove("e1g1");
        game.MakeUciMove("e8g8");
        game.MakeUciMove("b1c3");
        game.MakeUciMove("a7a6");
        game.MakeUciMove("d2d3");
        game.MakeUciMove("a6a5");
        game.MakeUciMove("c1d2");
        game.MakeUciMove("a5a4");
        game.MakeUciMove("d1e2");
        game.MakeUciMove("a4a3");
        game.MakeUciMove("a1e1");

        var pgn = Pgn.Format(Pgn.FromGame(game));

        await Assert.That(pgn).IsEqualTo(
            UnknownRosterTags + "[Result \"*\"]\n\n"
            + "1. e4 e5 2. Nf3 Nf6 3. Bc4 Bc5 4. O-O O-O 5. Nc3 a6 6. d3 a5 7. Bd2 a4 8. Qe2\n"
            + "a3 9. Rae1 *\n");
    }

    [Test]
    public async Task Format_DisambiguatesSameTargetKnightMoveByRank()
    {
        var game = new Game();
        game.MakeUciMove("g1f3");
        game.MakeUciMove("a7a6");
        game.MakeUciMove("f3d4");
        game.MakeUciMove("a6a5");
        game.MakeUciMove("d4b5");
        game.MakeUciMove("h7h6");
        game.MakeUciMove("b1c3");

        var pgn = Pgn.Format(Pgn.FromGame(game));

        await Assert.That(pgn).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. Nf3 a6 2. Nd4 a5 3. Nb5 h6 4. N1c3 *\n");
    }

    [Test]
    public async Task Parse_CommentsAfterMoves_ReturnsCommentForEachMove()
    {
        var record = Pgn.Parse("1. e4 {+0.35/18 1.2s} e5 {-0.20/17 0.9s} *");

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { "+0.35/18 1.2s", "-0.20/17 0.9s" }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_MoveWithoutComment_HasNullEntry()
    {
        var record = Pgn.Parse("1. e4 e5 {book} *");

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { null, "book" }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_NoComments_CommentsCountEqualsMainlineCount()
    {
        var record = Pgn.Parse("1. e4 e5 2. Nf3 *");

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { null, null, null }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_TwoCommentsAfterOneMove_JoinsWithSpace()
    {
        var record = Pgn.Parse("1. e4 {first} 1... {second} e5 *");

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { "first second", null }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_CommentAfterNag_AttachesToPrecedingMove()
    {
        var record = Pgn.Parse("1. e4 $1 {good} e5 *");

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { "good", null }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_CommentAfterVariation_AttachesToMoveBeforeVariation()
    {
        var record = Pgn.Parse("1. e4 (1. d4 d5) {main} e5 *");

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { "main", null }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_CommentInsideVariation_IsNotRetained()
    {
        var record = Pgn.Parse("1. e4 (1. d4 {side} d5 ;line\n) e5 *");

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { null, null }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_CommentBeforeFirstMove_IsNotRetained()
    {
        var record = Pgn.Parse("{intro} 1. e4 e5 *");

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { null, null }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_CommentAfterResult_IsNotRetained()
    {
        var record = Pgn.Parse("1. e4 e5 * {after}");

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { null, null }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_PaddedComment_IsTrimmed()
    {
        var record = Pgn.Parse("1. e4 {  +0.35/18 \n } *");

        await Assert.That(record.Comments[0]).IsEqualTo("+0.35/18");
    }

    [Test]
    public async Task Parse_EmptyComment_IsNull()
    {
        var record = Pgn.Parse("1. e4 {} e5 {  \n } *");

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { null, null }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Parse_LineCommentContainingBrace_KeepsBrace()
    {
        var record = Pgn.Parse("1. e4 ;score } 1\ne5 *");

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { "score } 1", null }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Format_CommentAfterWhiteMove_WritesBlackMoveNumber()
    {
        var pgn = Pgn.Format(Pgn.Parse("1. e4 {book} e5 *"));

        await Assert.That(pgn).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. e4 {book} 1... e5 *\n");
    }

    [Test]
    public async Task Format_MoveWithoutComment_WritesNothingAfterIt()
    {
        var pgn = Pgn.Format(Pgn.Parse("1. e4 {book} e5 2. Nf3 Nc6 {book} 3. Bb5 *"));

        await Assert.That(pgn).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. e4 {book} 1... e5 2. Nf3 Nc6 {book} 3. Bb5 *\n");
    }

    [Test]
    public async Task Format_ParsedEngineComments_RoundTrips()
    {
        var record = Pgn.Parse("1. e4 {+0.35/18 1.2s} e5 {-0.20/17 0.9s} *");

        var formatted = Pgn.Format(record);
        var reparsed = Pgn.Parse(formatted);

        await Assert.That(formatted).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. e4 {+0.35/18 1.2s} 1... e5 {-0.20/17 0.9s} *\n");
        await Assert.That(reparsed.Mainline).IsEquivalentTo(record.Mainline, CollectionOrdering.Matching);
        await Assert.That(reparsed.Comments).IsEquivalentTo(record.Comments, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Format_CommentContainingBrace_WritesLineComment()
    {
        var record = Pgn.Parse("1. e4 ;score } 1\ne5 *");

        var formatted = Pgn.Format(record);

        await Assert.That(formatted).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. e4 ;score } 1\n1... e5 *\n");
        await Assert.That(Pgn.Parse(formatted).Comments).IsEquivalentTo(record.Comments, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Format_CommentWithBraceAndLineBreak_RoundTripsExactly()
    {
        var record = Pgn.Parse("1. e4 {one\r\ntwo\rthree\nfour} ;five }\ne5 *");

        var formatted = Pgn.Format(record);
        var reparsed = Pgn.Parse(formatted);

        await Assert.That(record.Comments[0]).IsEqualTo("one\r\ntwo\rthree\nfour five }");
        await Assert.That(formatted).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. e4 {one\r\ntwo\rthree\nfour five} ;}\n1... e5 *\n");
        await Assert.That(reparsed.Comments).IsEquivalentTo(record.Comments, CollectionOrdering.Matching);
        await Assert.That(Pgn.Format(reparsed)).IsEqualTo(formatted);
    }

    [Test]
    public async Task Format_CommentLongerThanLine_DividesAtSpacesAndRoundTrips()
    {
        const string comment = "depth 18 seldep 27 score cp 35 nodes 123456 nps 98765 tbhits 0 time 1234 pv e2e4 e7e5 "
            + "g1f3 b8c6 f1b5 a7a6 b5a4 g8f6 e1g1 f8e7 f1e1 b7b5 a4b3 d7d6 c2c3 e8g8 h2h3 c6a5 b3c2 c7c5 d2d4 d8c7 "
            + "b1d2 c5d4 c3d4";
        var game = new Game();
        game.MakeSanMove("e4");
        var record = Pgn.FromGame(game, comments: [comment]);

        var formatted = Pgn.Format(record);

        await Assert.That(formatted).IsEqualTo(
            UnknownRosterTags + "[Result \"*\"]\n\n"
            + "1. e4 {depth 18 seldep 27 score cp 35 nodes 123456 nps 98765 tbhits 0 time}\n"
            + "{1234 pv e2e4 e7e5 g1f3 b8c6 f1b5 a7a6 b5a4 g8f6 e1g1 f8e7 f1e1 b7b5 a4b3 d7d6}\n"
            + "{c2c3 e8g8 h2h3 c6a5 b3c2 c7c5 d2d4 d8c7 b1d2 c5d4 c3d4} *\n");
        await Assert.That(Pgn.Parse(formatted).Comments).IsEquivalentTo(record.Comments, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Format_CommentWithoutSpaceLongerThanLine_GetsLineToItself()
    {
        var comment = new string('x', 120);
        var game = new Game();
        game.MakeSanMove("e4");

        var formatted = Pgn.Format(Pgn.FromGame(game, comments: [comment]));

        await Assert.That(formatted).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. e4\n{" + comment + "}\n*\n");
    }

    [Test]
    public async Task Format_TagLongerThanLine_WritesTagWholeAndStillWrapsMovetext()
    {
        var eventName = new string('E', 100);
        string[] shuffle = ["Nf3", "Nf6", "Ng1", "Ng8"];
        var game = new Game();
        for (var ply = 0; ply < 40; ply++)
        {
            game.MakeSanMove(shuffle[ply % shuffle.Length]);
        }

        var formatted = Pgn.Format(Pgn.FromGame(game, headers: new Dictionary<string, string> { ["Event"] = eventName }));
        var movetextLines = formatted[(formatted.IndexOf("\n\n", StringComparison.Ordinal) + 2)..].TrimEnd('\n').Split('\n');

        await Assert.That(formatted).StartsWith("[Event \"" + eventName + "\"]\n[Site \"?\"]\n");
        await Assert.That(movetextLines.Length).IsGreaterThan(1);
        await Assert.That(movetextLines.Where(line => line.Length > 79)).IsEmpty();
    }

    [Test]
    public async Task Format_CommentTooLongForRestOfLine_MovesWholeToNextLine()
    {
        const string comment = "Black's queen is overloaded after the knight jump.";
        var game = new Game();
        game.MakeSanMove("e4");
        game.MakeSanMove("e5");

        var formatted = Pgn.Format(Pgn.FromGame(game, comments: [comment, "+0.35/18 1.2s"]));

        await Assert.That(formatted).IsEqualTo(
            UnknownRosterTags + "[Result \"*\"]\n\n1. e4 {" + comment + "} 1... e5\n{+0.35/18 1.2s} *\n");
    }

    [Test]
    public async Task Format_LongGameWithEngineComments_KeepsLinesWithinWidthAndRoundTrips()
    {
        var record = CreateLongGameWithEngineComments();

        var formatted = Pgn.Format(record);
        var reparsed = Pgn.Parse(formatted);

        await Assert.That(formatted.Split('\n').Where(line => line.Length > 79)).IsEmpty();
        await Assert.That(reparsed.Mainline).IsEquivalentTo(record.Mainline, CollectionOrdering.Matching);
        await Assert.That(reparsed.Comments).IsEquivalentTo(record.Comments, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Format_ClockCommentsLongerThanLine_ReadBackAsOneGame()
    {
        const string clocks = "[%clk 0:01:00] [%eval 0.35] [%emt 0:00:02] [%clk 0:00:58] [%eval 0.41] [%emt 0:00:03]";
        var game = new Game();
        game.MakeSanMove("e4");
        game.MakeSanMove("e5");
        game.MakeSanMove("Nf3");
        game.MakeSanMove("Nc6");
        var record = Pgn.FromGame(game, comments: [clocks, clocks, clocks, clocks]);

        var formatted = Pgn.Format(record);
        var movetextLines = formatted[(formatted.IndexOf("\n\n", StringComparison.Ordinal) + 2)..].Split('\n');
        var entries = Pgn.ReadGames(new StringReader(formatted)).ToList();

        await Assert.That(movetextLines.Where(line => line.StartsWith('[') || line.StartsWith('%'))).IsEmpty();
        await Assert.That(entries.Count).IsEqualTo(1);
        await Assert.That(entries[0].Parse().Comments).IsEquivalentTo(record.Comments, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Format_TwoGamesJoinedWithLineBreak_ReadGamesReturnsBoth()
    {
        var firstRecord = CreateLongGameWithEngineComments();
        var second = new Game();
        second.MakeSanMove("d4");
        var secondRecord = Pgn.FromGame(
            second,
            comments: ["[%clk 0:01:00] [%eval 0.35] [%emt 0:00:02] [%clk 0:00:58] [%eval 0.41] [%emt 0:00:03]"]);

        var joined = Pgn.Format(firstRecord) + "\n" + Pgn.Format(secondRecord);
        var entries = Pgn.ReadGames(new StringReader(joined)).ToList();

        await Assert.That(entries.Count).IsEqualTo(2);
        await Assert.That(entries[0].Parse().Mainline).IsEquivalentTo(firstRecord.Mainline, CollectionOrdering.Matching);
        await Assert.That(entries[0].Parse().Comments).IsEquivalentTo(firstRecord.Comments, CollectionOrdering.Matching);
        await Assert.That(entries[1].Parse().Mainline).IsEquivalentTo(secondRecord.Mainline, CollectionOrdering.Matching);
        await Assert.That(entries[1].Parse().Comments).IsEquivalentTo(secondRecord.Comments, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Format_AfterLongerGameFromSetUpPosition_WritesOnlyTheNextGame()
    {
        var earlier = new Game(Fen.Parse("r3k2r/pppppppp/8/8/8/8/PPPPPPPP/R3K2R b KQkq - 0 40"));
        earlier.MakeSanMove("O-O");
        earlier.MakeSanMove("O-O-O");
        _ = Pgn.Format(Pgn.FromGame(earlier, comments: [string.Join(' ', Enumerable.Repeat("pv", 400)), "book"]));
        var game = new Game();
        game.MakeSanMove("e4");
        game.MakeSanMove("e5");

        var formatted = Pgn.Format(Pgn.FromGame(game));

        await Assert.That(formatted).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. e4 e5 *\n");
    }

    [Test]
    public async Task FromGame_Comments_FormatsAfterTheirMoves()
    {
        var game = new Game();
        game.MakeSanMove("e4");
        game.MakeSanMove("e5");
        game.MakeSanMove("Nf3");

        var record = Pgn.FromGame(game, comments: ["+0.35/18 1.2s", null, "book"]);

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { "+0.35/18 1.2s", null, "book" }, CollectionOrdering.Matching);
        await Assert.That(Pgn.Format(record)).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. e4 {+0.35/18 1.2s} 1... e5 2. Nf3 {book} *\n");
    }

    [Test]
    public async Task FromGame_PaddedAndBlankComments_TrimsAndTreatsBlankAsNull()
    {
        var game = new Game();
        game.MakeSanMove("e4");
        game.MakeSanMove("e5");

        var record = Pgn.FromGame(game, comments: ["  book \n", " \t "]);

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { "book", null }, CollectionOrdering.Matching);
    }

    [Test]
    public async Task FromGame_CommentCountDiffersFromMoves_Throws()
    {
        var game = new Game();
        game.MakeSanMove("e4");
        game.MakeSanMove("e5");

        var exception = Assert.Throws<ArgumentException>(() => Pgn.FromGame(game, comments: ["book"]));

        await Assert.That(exception.ParamName).IsEqualTo("comments");
    }

    [Test]
    public async Task FromGame_CommentContainingBrace_RoundTripsUnchanged()
    {
        var game = new Game();
        game.MakeSanMove("e4");
        game.MakeSanMove("e5");

        var record = Pgn.FromGame(game, comments: ["score } 1", "{nested} }"]);

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { "score } 1", "{nested} }" }, CollectionOrdering.Matching);
        await Assert.That(Pgn.Parse(Pgn.Format(record)).Comments).IsEquivalentTo(record.Comments, CollectionOrdering.Matching);
    }

    [Test]
    public async Task FromGame_CommentWithBraceAndLineBreaks_JoinsLinesOnlyInPartHoldingBoth()
    {
        var game = new Game();
        game.MakeSanMove("e4");
        game.MakeSanMove("e5");
        game.MakeSanMove("Nf3");

        var record = Pgn.FromGame(game, comments: ["one\r\ntwo}\rthree", "four\nfive }", "six\nseven eight}\r\nnine"]);

        await Assert.That(record.Comments).IsEquivalentTo(
            new string?[] { "one two} three", "four\nfive }", "six\nseven eight} nine" },
            CollectionOrdering.Matching);
        await Assert.That(Pgn.Parse(Pgn.Format(record)).Comments).IsEquivalentTo(record.Comments, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("1. e4 ;score } 1\ne5 *", new[] { "score } 1", null })]
    [Arguments("1. e4 e5 ;} after black\n2. Nf3 *", new[] { null, "} after black", null })]
    [Arguments("1. e4 {a\nb} ;c }\ne5 *", new[] { "a\nb c }", null })]
    [Arguments("1. e4 {first} ;second\ne5 {third} ;fourth }\n*", new[] { "first second", "third fourth }" })]
    [Arguments("1. e4 {one\r\ntwo} e5 {three\r\nfour} *", new[] { "one\r\ntwo", "three\r\nfour" })]
    [Arguments("1. e4 {one\r\ntwo} ;}\r\ne5 ;\t}\t\r\n*", new[] { "one\r\ntwo }", "}" })]
    public async Task FromGame_ParsedComments_RoundTripThroughFormat(string pgn, string?[] expectedComments)
    {
        var parsed = Pgn.Parse(pgn);

        var record = Pgn.FromGame(parsed.CreateGame(), comments: parsed.Comments);
        var reparsed = Pgn.Parse(Pgn.Format(record));

        await Assert.That(record.Comments).IsEquivalentTo(expectedComments, CollectionOrdering.Matching);
        await Assert.That(reparsed.Comments).IsEquivalentTo(record.Comments, CollectionOrdering.Matching);
    }

    [Test]
    public async Task FromGame_NullComments_HasNullForEveryMove()
    {
        var game = new Game();
        game.MakeSanMove("e4");
        game.MakeSanMove("e5");

        var record = Pgn.FromGame(game);

        await Assert.That(record.Comments).IsEquivalentTo(new string?[] { null, null }, CollectionOrdering.Matching);
        await Assert.That(Pgn.Format(record)).IsEqualTo(UnknownRosterTags + "[Result \"*\"]\n\n1. e4 e5 *\n");
    }

    private static PgnRecord CreateLongGameWithEngineComments()
    {
        const string shortComment = "+0.35/18 1.2s";
        const string longComment = "+0.35/18 1.2s pv Nf3 Nf6 Ng1 Ng8 Nf3 Nf6 Ng1 Ng8 Nc3 Nc6 Nb1 Nb8 Nc3 Nc6 Nb1 Nb8 "
            + "Nf3 Nf6 Ng1 Ng8 Nc3 Nc6 Nb1 Nb8";
        string[] shuffle = ["Nf3", "Nf6", "Ng1", "Ng8"];
        var game = new Game();
        for (var ply = 0; ply < 100; ply++)
        {
            game.MakeSanMove(shuffle[ply % shuffle.Length]);
        }

        var comments = Enumerable.Range(0, 100).Select(ply => ply % 8 == 0 ? longComment : shortComment).ToArray();
        return Pgn.FromGame(game, comments: comments);
    }
}
