using System.Collections.Concurrent;
using ChessLite;
using ChessLite.Parsing;
using ChessLite.Syzygy;

namespace ChessLite.Tests;

public class SyzygyTablebasesTests
{
    private const string KingAndPawnWin = "4k3/8/8/8/8/8/4P3/4K3 w - - 0 1";
    private const string PawnPushOrKingMoveWins = "4k3/8/4K3/8/4P3/8/8/8 w - - 0 1";
    private const string PawnPushOrKingMoveWinsAtClock98 = "4k3/8/4K3/8/4P3/8/8/8 w - - 98 60";
    private const string PawnPushOrKingMoveWinsAtClock99 = "4k3/8/4K3/8/4P3/8/8/8 w - - 99 60";
    private const string QueenWin = "8/8/8/8/8/8/1k6/3QK3 w - - 0 1";
    private const string QueenLoss = "8/8/8/8/8/8/1k6/3QK3 b - - 0 1";
    private const string QueenLossOneIndexBelowTheSparseIndexAnchor = "8/8/8/8/8/1K6/3k1Q2/8 b - - 0 1";
    private const string QueenTable = "KQvK.rtbw";
    private const string QueenDtzTable = "KQvK.rtbz";
    private const int QueenTableGroupOrder = 5;
    private const int QueenTableThirdPiece = 8;
    private const int QueenTableBlockSizeBits = 13;
    private const int QueenTableIndexBits = 14;
    private const int QueenTableRealBlockCount = 16;
    private const int QueenTableMaxCodeLength = 20;
    private const int QueenTableMinCodeLength = 21;
    private const int QueenTableSymbolCount = 36;
    private const int QueenTableSymbols = 38;
    private const byte QueenTableSymbolsDefined = 17;
    private const int QueenTableLengthWithOneSixteenByteBlock = 144;
    private const int QueenTableWhiteToMoveValue = 11;
    private const int QueenTablePaddingBlockCount = 15;
    private const int QueenTableOneBitCodeSymbol = 22;
    private const int QueenTableTwoBitCodeFirstSymbol = 24;
    private const int QueenTableSparseIndexBlock = 90;
    private const int QueenTableSparseIndexOffset = 94;
    private const int QueenTableBlockSizes = 96;
    private const int QueenTableSecondBlock = 192;
    private const int QueenTableBlockLength = 64;
    private const int QueenDtzTableFlags = 10;
    private const int QueenDtzTableIndexTable = 686;
    private const int QueenDtzTableIndexAndSizeTablesLength = 24;
    private const int QueenDtzTableThirdBlock = 1792;
    private const int QueenDtzTableBlockLength = 512;
    private const byte DtzMappedFlag = 2;
    private const byte DtzWideMapFlag = 16;
    private const int WhitePawn = 1;
    private const int BlackPawn = 9;

    private const int ConcurrentProbeThreads = 8;
    private const int ConcurrentProbeRounds = 25;

    private static readonly string ThreePieceTables = Path.Combine(AppContext.BaseDirectory, "TestData", "Syzygy");

    private static readonly string[] ConcurrentProbeFens =
    [
        KingAndPawnWin,
        Mirror(KingAndPawnWin),
        PawnPushOrKingMoveWinsAtClock98,
        QueenWin,
        Mirror(QueenWin),
        "8/8/8/3k4/8/8/8/R3K3 b - - 0 1",
        "8/4P3/8/8/8/8/k7/4K3 w - - 0 1",
        "8/8/8/8/8/4k3/8/3BK3 w - - 0 1",
        "8/8/8/8/8/4k3/8/3NK3 b - - 0 1",
    ];

    [Test]
    [Arguments("8/8/8/8/8/4k3/4P3/4K3 w - - 0 1", SyzygyWdl.Draw, 0)]
    [Arguments(KingAndPawnWin, SyzygyWdl.Win, 9)]
    [Arguments(PawnPushOrKingMoveWins, SyzygyWdl.Win, 1)]
    [Arguments("5k2/5P2/5K2/8/8/8/8/8 w - - 0 1", SyzygyWdl.Win, 5)]
    [Arguments("8/k7/8/8/8/8/5KP1/8 b - - 0 1", SyzygyWdl.Loss, -2)]
    public async Task Probe_KingAndPawnAgainstKing_MatchesKnownWdlAndDtz(string fen, SyzygyWdl expectedWdl, int expectedDtz)
    {
        await AssertProbe(fen, expectedWdl, expectedDtz);
    }

    [Test]
    [Arguments("8/8/8/8/8/8/1k6/3QK3 b - - 0 1", -12)]
    [Arguments("8/8/8/3k4/8/8/8/R3K3 b - - 0 1", -28)]
    public async Task Probe_SideToMoveLoses_ReturnsNegativeDtz(string fen, int expectedDtz)
    {
        await AssertProbe(fen, SyzygyWdl.Loss, expectedDtz);
    }

    [Test]
    public async Task Probe_Promotion_WinsWithDtzOne()
    {
        await AssertProbe("8/4P3/8/8/8/8/k7/4K3 w - - 0 1", SyzygyWdl.Win, 1);
    }

    [Test]
    public async Task Probe_Checkmate_IsLossWithDtzMinusOne()
    {
        await AssertProbe("7k/6Q1/6K1/8/8/8/8/8 b - - 0 1", SyzygyWdl.Loss, -1);
    }

    [Test]
    [Arguments("8/8/8/8/8/8/1k6/2Q1K3 b - - 0 1")]
    [Arguments("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1")]
    [Arguments("5k2/5P2/5K2/8/8/8/8/8 b - - 0 1")]
    [Arguments("8/8/8/8/8/4k3/8/3BK3 w - - 0 1")]
    [Arguments("8/8/8/8/8/4k3/8/3NK3 b - - 0 1")]
    [Arguments("8/8/8/8/8/4k3/8/4K3 w - - 0 1")]
    public async Task Probe_QueenCaptureStalemateOrBareMinorPiece_IsDraw(string fen)
    {
        await AssertProbe(fen, SyzygyWdl.Draw, 0);
    }

    [Test]
    public async Task TryProbeRoot_KingAndPawnAgainstKing_RanksOnlyKingAdvancesAsWins()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);

        var source = ProbeRoot(tables, new Game(Fen.Parse(KingAndPawnWin)), useRule50: true, out var moves);

        await Assert.That(source).IsEqualTo(SyzygyRootTables.Dtz);
        await Assert.That(moves.Count).IsEqualTo(6);
        await Assert.That(moves["e1d2"].Wdl).IsEqualTo(SyzygyWdl.Win);
        await Assert.That(moves["e1d2"].Dtz).IsEqualTo(9);
        await Assert.That(moves["e1f2"].Wdl).IsEqualTo(SyzygyWdl.Win);
        await Assert.That(moves["e2e4"].Wdl).IsEqualTo(SyzygyWdl.Draw);
        await Assert.That(moves["e2e4"].Dtz).IsEqualTo(0);
        await Assert.That(moves["e1d1"].Wdl).IsEqualTo(SyzygyWdl.Draw);
        await Assert.That(moves["e1d2"].Rank).IsGreaterThan(moves["e2e4"].Rank);
        await Assert.That(moves["e1d2"].Rank).IsEqualTo(moves["e1f2"].Rank);
    }

    [Test]
    public async Task TryProbeRoot_Promotions_OnlyQueenAndRookWin()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);

        ProbeRoot(tables, new Game(Fen.Parse("8/4P3/8/8/8/8/k7/4K3 w - - 0 1")), useRule50: true, out var moves);

        await Assert.That(moves["e7e8q"].Wdl).IsEqualTo(SyzygyWdl.Win);
        await Assert.That(moves["e7e8q"].Dtz).IsEqualTo(1);
        await Assert.That(moves["e7e8r"].Wdl).IsEqualTo(SyzygyWdl.Win);
        await Assert.That(moves["e7e8b"].Wdl).IsEqualTo(SyzygyWdl.Draw);
        await Assert.That(moves["e7e8n"].Wdl).IsEqualTo(SyzygyWdl.Draw);
        await Assert.That(moves["e1d2"].Dtz).IsEqualTo(3);
    }

    [Test]
    public async Task TryProbeRoot_LosingSide_ReportsEachMoveAsLossWithItsDtz()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);

        ProbeRoot(tables, new Game(Fen.Parse("8/8/8/8/8/8/1k6/3QK3 b - - 0 1")), useRule50: true, out var moves);

        await Assert.That(moves.Count).IsEqualTo(3);
        await Assert.That(moves["b2a2"].Wdl).IsEqualTo(SyzygyWdl.Loss);
        await Assert.That(moves["b2a2"].Dtz).IsEqualTo(-8);
        await Assert.That(moves["b2a3"].Dtz).IsEqualTo(-10);
        await Assert.That(moves["b2c3"].Dtz).IsEqualTo(-12);
    }

    [Test]
    public async Task TryProbeRoot_MatingMove_HasDtzOne()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);

        ProbeRoot(tables, new Game(Fen.Parse("7k/8/6K1/8/8/8/8/5Q2 w - - 0 1")), useRule50: true, out var moves);

        await Assert.That(moves["f1f8"].Dtz).IsEqualTo(1);
        await Assert.That(moves["f1f7"].Wdl).IsEqualTo(SyzygyWdl.Draw);
    }

    [Test]
    public async Task TryProbeRoot_NearFiftyMoveLimit_OnlyZeroingMoveKeepsTheWin()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);

        ProbeRoot(tables, new Game(Fen.Parse(PawnPushOrKingMoveWinsAtClock98)), useRule50: true, out var moves);

        await Assert.That(moves["e4e5"].Wdl).IsEqualTo(SyzygyWdl.Win);
        await Assert.That(moves["e4e5"].Dtz).IsEqualTo(1);
        await Assert.That(moves["e6d6"].Wdl).IsEqualTo(SyzygyWdl.CursedWin);
        await Assert.That(moves["e6d6"].Dtz).IsEqualTo(3);
        await Assert.That(moves["e6d5"].Wdl).IsEqualTo(SyzygyWdl.Draw);
        await Assert.That(moves["e4e5"].Rank).IsGreaterThan(moves["e6d6"].Rank);
        await Assert.That(moves["e6d6"].Rank).IsGreaterThan(moves["e6d5"].Rank);
    }

    [Test]
    public async Task TryProbeRoot_FiftyMoveRuleIgnored_CountsLateWinAsWin()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);

        ProbeRoot(tables, new Game(Fen.Parse(PawnPushOrKingMoveWinsAtClock98)), useRule50: false, out var moves);

        await Assert.That(moves["e6d6"].Wdl).IsEqualTo(SyzygyWdl.Win);
        await Assert.That(moves["e4e5"].Rank).IsGreaterThan(moves["e6d6"].Rank);
    }

    [Test]
    public async Task TryProbeRoot_WithoutRepetition_RanksSafeWinsEqually()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);

        ProbeRoot(tables, new Game(Fen.Parse(PawnPushOrKingMoveWins)), useRule50: true, out var moves);

        await Assert.That(moves["e6d6"].Wdl).IsEqualTo(SyzygyWdl.Win);
        await Assert.That(moves["e4e5"].Rank).IsEqualTo(moves["e6d6"].Rank);
    }

    [Test]
    public async Task TryProbeRoot_AfterRepetition_RanksFasterWinHigher()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);
        var game = new Game(Fen.Parse(PawnPushOrKingMoveWins));
        foreach (var move in (string[])["e6d6", "e8d8", "d6e6", "d8e8"])
        {
            game.MakeUciMove(move);
        }

        ProbeRoot(tables, game, useRule50: true, out var moves);

        await Assert.That(moves["e4e5"].Wdl).IsEqualTo(SyzygyWdl.Win);
        await Assert.That(moves["e6d6"].Wdl).IsEqualTo(SyzygyWdl.Win);
        await Assert.That(moves["e4e5"].Rank).IsGreaterThan(moves["e6d6"].Rank);
    }

    [Test]
    public async Task TryProbeRoot_MoveThatRepeatsThePositionThreeTimes_IsDraw()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);
        var game = new Game(Fen.Parse(QueenWin));
        ProbeRoot(tables, game, useRule50: true, out var freshMoves);
        foreach (var move in (string[])["e1e2", "b2a2", "e2e1", "a2b2", "e1e2", "b2a2", "e2e1", "a2b2"])
        {
            game.MakeUciMove(move);
        }

        ProbeRoot(tables, game, useRule50: true, out var moves);

        await Assert.That(freshMoves["e1e2"].Wdl).IsEqualTo(SyzygyWdl.Win);
        await Assert.That(moves["e1e2"].Wdl).IsEqualTo(SyzygyWdl.Draw);
        await Assert.That(moves["e1e2"].Dtz).IsEqualTo(0);
        await Assert.That(moves["e1d2"].Wdl).IsEqualTo(SyzygyWdl.Win);
    }

    [Test]
    public async Task TryProbeRoot_MoveThatRepeatsThePositionRightAfterThePawnPushTwice_IsDraw()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);
        var game = new Game(Fen.Parse(PawnPushOrKingMoveWins));
        foreach (var move in (string[])["e6d6", "e8d8", "d6e6", "d8e8", "e4e5", "e8d8", "e6d6", "d8e8", "d6e6", "e8d8", "e6d6", "d8e8"])
        {
            game.MakeUciMove(move);
        }

        ProbeRoot(tables, new Game(game.Position), useRule50: true, out var freshMoves);
        ProbeRoot(tables, game, useRule50: true, out var moves);

        await Assert.That(freshMoves["d6e6"].Wdl).IsEqualTo(SyzygyWdl.Win);
        await Assert.That(moves["d6e6"].Wdl).IsEqualTo(SyzygyWdl.Draw);
    }

    [Test]
    public async Task TryProbeRoot_MoveThatRepeatsOnlyPositionsBeforeANullMove_IsNotDraw()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);
        var game = new Game(Fen.Parse(QueenWin));
        foreach (var move in (string[])["e1e2", "b2a2", "e2e1", "a2b2", "e1e2", "b2a2", "e2e1", "a2b2"])
        {
            game.MakeUciMove(move);
        }

        game.MakeNullMove();
        game.MakeUciMove("b2a3");
        game.MakeUciMove("e1e2");

        ProbeRoot(tables, game, useRule50: true, out var moves);

        await Assert.That(moves["a3a2"].Wdl).IsEqualTo(SyzygyWdl.Loss);
    }

    [Test]
    public async Task TryProbeRoot_MoveThatRepeatsPositionsMoreThan256PliesBack_IsDraw()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);
        var game = new Game(Fen.Parse(QueenWin));
        string[] twoKingStepsToE2 = ["e1e2", "b2a2", "e2e1", "a2b2", "e1e2", "b2a2", "e2e1", "a2b2"];
        string[] kingStepToF1 = ["e1f1", "b2a2", "f1e1", "a2b2"];
        foreach (var move in twoKingStepsToE2.Concat(Enumerable.Repeat(kingStepToF1, 64).SelectMany(moves => moves)))
        {
            game.MakeUciMove(move);
        }

        ProbeRoot(tables, game, useRule50: false, out var moves);

        await Assert.That(moves["e1e2"].Wdl).IsEqualTo(SyzygyWdl.Draw);
        await Assert.That(moves["e1d2"].Wdl).IsEqualTo(SyzygyWdl.Win);
    }

    [Test]
    public async Task TryProbeRoot_GameWithHistoryAfterWarmup_DoesNotAllocate()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);
        var game = new Game(Fen.Parse(QueenWin));
        foreach (var move in (string[])["e1e2", "b2a2", "e2e1", "a2b2"])
        {
            game.MakeUciMove(move);
        }

        var rootMoves = new SyzygyRootMove[SyzygyTablebases.MaxRootMoves];
        var ranked = 0;

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 100, () => tables.TryProbeRoot(game, useRule50: true, rootMoves, out ranked, out _));

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(ranked).IsGreaterThan(0);
    }

    [Test]
    public async Task TryProbeRoot_WithoutDtzFiles_RanksByWdl()
    {
        using var directory = CopyWdlTables();
        using var tables = SyzygyTablebases.Load(directory.Path);
        var game = new Game(Fen.Parse(KingAndPawnWin));

        var source = ProbeRoot(tables, game, useRule50: true, out var moves);

        await Assert.That(source).IsEqualTo(SyzygyRootTables.Wdl);
        await Assert.That(tables.DtzTableCount).IsEqualTo(0);
        await Assert.That(tables.TryProbeDtz(game.Position, out _)).IsFalse();
        await Assert.That(moves["e1d2"].Wdl).IsEqualTo(SyzygyWdl.Win);
        await Assert.That(moves["e1d2"].Dtz).IsNull();
        await Assert.That(moves["e2e4"].Wdl).IsEqualTo(SyzygyWdl.Draw);
        await Assert.That(moves["e1d2"].Rank).IsGreaterThan(moves["e2e4"].Rank);
    }

    [Test]
    [Arguments(false, SyzygyWdl.Win)]
    [Arguments(true, SyzygyWdl.Draw)]
    public async Task TryProbeRoot_WithoutDtzFilesAtClock99_DrawsQuietWinOnlyUnderFiftyMoveRule(bool useRule50, SyzygyWdl expectedQuietWin)
    {
        using var directory = CopyWdlTables();
        using var tables = SyzygyTablebases.Load(directory.Path);

        var source = ProbeRoot(tables, new Game(Fen.Parse(PawnPushOrKingMoveWinsAtClock99)), useRule50, out var moves);

        await Assert.That(source).IsEqualTo(SyzygyRootTables.Wdl);
        await Assert.That(moves["e6d6"].Wdl).IsEqualTo(expectedQuietWin);
        await Assert.That(moves["e4e5"].Wdl).IsEqualTo(SyzygyWdl.Win);
        await Assert.That(moves["e6d5"].Wdl).IsEqualTo(SyzygyWdl.Draw);
    }

    [Test]
    public async Task TryProbeRoot_NullGame_ThrowsArgumentNullException()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);

        await Assert.That(() => tables.TryProbeRoot(null!, useRule50: true, new SyzygyRootMove[SyzygyTablebases.MaxRootMoves], out _, out _)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task TryProbeRoot_SpanShorterThanMaxRootMoves_ThrowsArgumentException()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);
        var game = new Game(Fen.Parse(KingAndPawnWin));

        await Assert.That(() => tables.TryProbeRoot(game, useRule50: true, new SyzygyRootMove[SyzygyTablebases.MaxRootMoves - 1], out _, out _)).Throws<ArgumentException>();
    }

    [Test]
    [Arguments("4k3/8/8/8/8/8/8/R3K3 w Q - 0 1")]
    [Arguments("4k3/8/8/8/8/8/8/1Q1QK3 w - - 0 1")]
    [Arguments("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1")]
    public async Task Probe_CastlingRightsOrMaterialOutsideTheTables_Fails(string fen)
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);
        var game = new Game(Fen.Parse(fen));
        var rootMoves = new SyzygyRootMove[SyzygyTablebases.MaxRootMoves];

        await Assert.That(tables.TryProbeWdl(game.Position, out _)).IsFalse();
        await Assert.That(tables.TryProbeDtz(game.Position, out _)).IsFalse();
        await Assert.That(tables.TryProbeRoot(game, useRule50: true, rootMoves, out var count, out var source)).IsFalse();
        await Assert.That(count).IsEqualTo(0);
        await Assert.That(source).IsEqualTo(SyzygyRootTables.None);
    }

    [Test]
    [Arguments("8/8/8/8/8/8/6kK/Q7 w - - 0 1")]
    [Arguments("8/8/8/8/8/8/6kK/Q7 b - - 0 1")]
    [Arguments("8/8/8/8/8/8/1k6/1Q2K3 w - - 0 1")]
    public async Task Probe_SideNotToMoveInCheck_Fails(string fen)
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);
        var game = new Game(Fen.Parse(fen));
        var before = (Fen.Format(game), game.Position.ZobristHash);
        var rootMoves = new SyzygyRootMove[SyzygyTablebases.MaxRootMoves];

        await Assert.That(tables.TryProbeWdl(game.Position, out _)).IsFalse();
        await Assert.That(tables.TryProbeDtz(game.Position, out _)).IsFalse();
        await Assert.That(tables.TryProbeRoot(game, useRule50: true, rootMoves, out var count, out var source)).IsFalse();
        await Assert.That(count).IsEqualTo(0);
        await Assert.That(source).IsEqualTo(SyzygyRootTables.None);
        await Assert.That((Fen.Format(game), game.Position.ZobristHash)).IsEqualTo(before);
    }

    [Test]
    public async Task Probe_LeavesTheGameUnchanged()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);
        var game = new Game(Fen.Parse(PawnPushOrKingMoveWinsAtClock98));
        var before = (Fen.Format(game), game.Position.ZobristHash);

        tables.TryProbeWdl(game.Position, out _);
        tables.TryProbeDtz(game.Position, out _);
        ProbeRoot(tables, game, useRule50: true, out _);

        await Assert.That((Fen.Format(game), game.Position.ZobristHash)).IsEqualTo(before);
    }

    [Test]
    public async Task TryProbeWdl_EveryLegalThreePiecePosition_Succeeds()
    {
        const int LegalPositions = 3_891_168;
        PieceType[] thirdPieces =
        [
            PieceType.WhiteQueen, PieceType.WhiteRook, PieceType.WhiteBishop, PieceType.WhiteKnight, PieceType.WhitePawn,
            PieceType.BlackQueen, PieceType.BlackRook, PieceType.BlackBishop, PieceType.BlackKnight, PieceType.BlackPawn,
        ];
        using var tables = SyzygyTablebases.Load(ThreePieceTables);

        var probes = await Task.WhenAll(thirdPieces.Select(thirdPiece => Task.Run(() => ProbeEveryLegalPlacement(tables, thirdPiece))));

        await Assert.That(probes.SelectMany(probe => probe.Unresolved)).IsEmpty();
        await Assert.That(probes.Sum(probe => probe.Probed)).IsEqualTo(LegalPositions);
    }

    [Test]
    public async Task Load_ThreePieceTables_ReportsLargestPieceCount()
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);

        await Assert.That(tables.MaxPieces).IsEqualTo(3);
        await Assert.That(tables.WdlTableCount).IsEqualTo(5);
        await Assert.That(tables.DtzTableCount).IsEqualTo(5);
    }

    [Test]
    public async Task Load_WdlAndDtzInSeparateDirectories_FindsBoth()
    {
        using var wdlDirectory = new TempDirectory();
        using var dtzDirectory = new TempDirectory();
        File.Copy(Path.Combine(ThreePieceTables, "KQvK.rtbw"), Path.Combine(wdlDirectory.Path, "KQvK.rtbw"));
        File.Copy(Path.Combine(ThreePieceTables, "KQvK.rtbz"), Path.Combine(dtzDirectory.Path, "KQvK.rtbz"));
        var missingDirectory = Path.Combine(wdlDirectory.Path, "missing");

        using var tables = SyzygyTablebases.Load(string.Join(Path.PathSeparator, missingDirectory, wdlDirectory.Path, dtzDirectory.Path));

        await Assert.That(tables.WdlTableCount).IsEqualTo(1);
        await Assert.That(tables.DtzTableCount).IsEqualTo(1);
        await Assert.That(tables.TryProbeDtz(Fen.Parse(QueenWin), out var dtz)).IsTrue();
        await Assert.That(dtz).IsEqualTo(7);
    }

    [Test]
    [Arguments((string?)null)]
    [Arguments("")]
    [Arguments("<empty>")]
    public async Task Load_NoPath_HasNoTables(string? syzygyPath)
    {
        using var tables = SyzygyTablebases.Load(syzygyPath);

        await Assert.That(tables.MaxPieces).IsEqualTo(0);
        await Assert.That(tables.TryProbeWdl(Fen.Parse(QueenWin), out _)).IsFalse();
    }

    [Test]
    [Arguments("KQvKQ", 4)]
    [Arguments("KRPvKR", 5)]
    [Arguments("KRBNvKQN", 7)]
    [Arguments("KQRBNvK", 6)]
    [Arguments("KQRBNPvK", 7)]
    [Arguments("KQNvKRBN", 0)]
    [Arguments("KvKQ", 0)]
    public async Task Load_FileNamedForMaterial_IsFoundOnlyUnderItsStandardName(string material, int expectedMaxPieces)
    {
        using var directory = new TempDirectory();
        directory.Write($"{material}.rtbw", new byte[16]);

        using var tables = SyzygyTablebases.Load(directory.Path);

        await Assert.That(tables.MaxPieces).IsEqualTo(expectedMaxPieces);
    }

    [Test]
    public async Task Load_IncompleteFile_SkipsTheTable()
    {
        using var directory = new TempDirectory();
        var complete = File.ReadAllBytes(Path.Combine(ThreePieceTables, "KQvK.rtbw"));
        directory.Write("KQvK.rtbw", complete[..^1]);

        using var tables = SyzygyTablebases.Load(directory.Path);

        await Assert.That(tables.WdlTableCount).IsEqualTo(0);
    }

    [Test]
    public async Task Load_IncompleteFileInAnEarlierDirectory_SkipsTheTableInLaterDirectories()
    {
        using var earlierDirectory = new TempDirectory();
        using var laterDirectory = new TempDirectory();
        var complete = File.ReadAllBytes(Path.Combine(ThreePieceTables, QueenTable));
        earlierDirectory.Write(QueenTable, complete[..^1]);
        laterDirectory.Write(QueenTable, complete);

        using var tables = SyzygyTablebases.Load(string.Join(Path.PathSeparator, earlierDirectory.Path, laterDirectory.Path));

        await Assert.That(tables.WdlTableCount).IsEqualTo(0);
    }

    [Test]
    public async Task Load_FileNamedInLowercase_IsFoundOnlyWhereTheFileSystemMatchesTheStandardName()
    {
        using var directory = new TempDirectory();
        directory.Write("kqvk.rtbw", File.ReadAllBytes(Path.Combine(ThreePieceTables, "KQvK.rtbw")));
        var fileSystemMatches = File.Exists(Path.Combine(directory.Path, "KQvK.rtbw"));

        using var tables = SyzygyTablebases.Load(directory.Path);

        await Assert.That(tables.WdlTableCount).IsEqualTo(fileSystemMatches ? 1 : 0);
    }

    [Test]
    public async Task Probe_CorruptedTable_Fails()
    {
        using var directory = new TempDirectory();
        var corrupted = File.ReadAllBytes(Path.Combine(ThreePieceTables, "KQvK.rtbw"));
        corrupted[0] ^= 0xff;
        directory.Write("KQvK.rtbw", corrupted);

        using var tables = SyzygyTablebases.Load(directory.Path);

        await Assert.That(tables.WdlTableCount).IsEqualTo(1);
        await Assert.That(tables.TryProbeWdl(Fen.Parse(QueenWin), out _)).IsFalse();
    }

    [Test]
    public async Task Probe_IndexBitsAboveThirtyOne_Fails()
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenLoss, table =>
        {
            table[QueenTableIndexBits] = 63;
            return table;
        });
    }

    [Test]
    public async Task Probe_BlockSizeBitsAboveThirtyOneInTruncatedFile_Fails()
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenLoss, table =>
        {
            table[QueenTableBlockSizeBits] = 63;
            table[QueenTableRealBlockCount] = 1;
            return table[..QueenTableLengthWithOneSixteenByteBlock];
        });
    }

    [Test]
    public async Task Probe_CompressedDataEndingAtEndOfFile_Fails()
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenLoss, table =>
        {
            table[QueenTableBlockSizeBits] = 4;
            table[QueenTableRealBlockCount] = 1;
            return table[..QueenTableLengthWithOneSixteenByteBlock];
        });
    }

    [Test]
    public async Task Probe_NoCompressedBlocks_Fails()
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenLoss, table =>
        {
            table[QueenTableRealBlockCount] = 0;
            return table;
        });
    }

    [Test]
    public async Task Probe_NoSymbols_Fails()
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenLoss, table =>
        {
            table[QueenTableSymbolCount] = 0;
            return table;
        });
    }

    [Test]
    public async Task Probe_CodeLengthAboveThirtyTwo_Fails()
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenLoss, table =>
        {
            table[QueenTableMaxCodeLength] = 39;
            table[QueenTableMinCodeLength] = 33;
            return table;
        });
    }

    [Test]
    [Arguments(0)]
    [Arguments(11)]
    public async Task Probe_SymbolDefinedThroughItself_Fails(int symbolRedefinedAsTwoOfSymbolZero)
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenLoss, table =>
        {
            table.AsSpan(QueenTableSymbols + 3 * symbolRedefinedAsTwoOfSymbolZero, 3).Clear();
            return table;
        });
    }

    [Test]
    public async Task Probe_SparseIndexBlockPastTheSizeTable_Fails()
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenLoss, table =>
        {
            table.AsSpan(QueenTableSparseIndexBlock, sizeof(uint)).Fill(0xff);
            return table;
        });
    }

    [Test]
    public async Task Probe_BlockWalkBeforeTheFirstBlock_Fails()
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenLossOneIndexBelowTheSparseIndexAnchor, table =>
        {
            table.AsSpan(QueenTableSparseIndexOffset, sizeof(ushort)).Clear();
            return table;
        });
    }

    [Test]
    public async Task Probe_BlockWalkPastTheSizeTable_Fails()
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenLoss, table =>
        {
            table.AsSpan(QueenTableBlockSizes).Clear();
            return table;
        });
    }

    [Test]
    public async Task Probe_BlockWalkEndingInAPaddingBlock_Fails()
    {
        const byte PaddingBlocks = 2;
        const byte LastPaddingBlock = 3;
        await AssertProbeFailsOnCorruptedQueenTable(QueenLossOneIndexBelowTheSparseIndexAnchor, table =>
        {
            table[QueenTablePaddingBlockCount] = PaddingBlocks;
            table[QueenTableSparseIndexBlock] = LastPaddingBlock;
            table.AsSpan(QueenTableSparseIndexOffset, sizeof(ushort)).Clear();
            return table;
        });
    }

    [Test]
    public async Task Probe_BlockHoldingFewerValuesThanItsSize_Fails()
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenLoss, table =>
        {
            table.AsSpan(QueenTableSecondBlock, QueenTableBlockLength).Clear();
            return table;
        });
    }

    [Test]
    public async Task Probe_CodeForTheSymbolAfterTheLast_Fails()
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenLoss, table =>
        {
            table[QueenTableTwoBitCodeFirstSymbol] = QueenTableSymbolsDefined - 1;
            table[QueenTableOneBitCodeSymbol] = QueenTableSymbolsDefined;
            return table;
        });
    }

    [Test]
    public async Task Probe_WdlValueAboveFour_FailsWdlAndDtz()
    {
        using var directory = CopyQueenTables(QueenTable, table =>
        {
            table[QueenTableWhiteToMoveValue] = 5;
            return table;
        });
        using var tables = SyzygyTablebases.Load(directory.Path);
        var position = Fen.Parse(QueenWin);
        var before = (Fen.Format(position), position.ZobristHash);

        await Assert.That(tables.DtzTableCount).IsEqualTo(1);
        await Assert.That(tables.TryProbeWdl(position, out _)).IsFalse();
        await Assert.That(tables.TryProbeDtz(position, out _)).IsFalse();
        await Assert.That((Fen.Format(position), position.ZobristHash)).IsEqualTo(before);
    }

    [Test]
    public async Task TryProbeRoot_MoveIntoCorruptedBlock_RanksNothingAndRestoresTheGame()
    {
        using var directory = CopyQueenTables(QueenTable, table =>
        {
            table.AsSpan(QueenTableSecondBlock, QueenTableBlockLength).Clear();
            return table;
        });
        using var tables = SyzygyTablebases.Load(directory.Path);
        var game = new Game(Fen.Parse(QueenWin));
        var before = (Fen.Format(game), game.Position.ZobristHash);

        var rootResolves = tables.TryProbeWdl(game.Position, out _);
        var source = ProbeRoot(tables, game, useRule50: true, out var moves);

        await Assert.That(rootResolves).IsTrue();
        await Assert.That(source).IsEqualTo(SyzygyRootTables.None);
        await Assert.That(moves.Count).IsEqualTo(0);
        await Assert.That((Fen.Format(game), game.Position.ZobristHash)).IsEqualTo(before);
    }

    [Test]
    [Arguments(DtzMappedFlag, 1)]
    [Arguments(DtzMappedFlag | DtzWideMapFlag, 2)]
    public async Task Probe_DtzValuePastTheEndOfItsMap_FailsDtzAndRanksRootMovesByWdl(byte flags, int mapEntryLength)
    {
        const int MapsPerTable = 4;
        const byte FirstMapEntries = 1;
        var mapsLength = mapEntryLength * (MapsPerTable + FirstMapEntries);
        var mapsLengthPaddedToEven = mapsLength + (mapsLength & 1);
        await AssertDtzProbeFailsOnCorruptedQueenDtzTable(table =>
        {
            var tables = table.AsSpan(QueenDtzTableIndexTable, QueenDtzTableIndexAndSizeTablesLength);
            tables.CopyTo(table.AsSpan(QueenDtzTableIndexTable + mapsLengthPaddedToEven));
            table.AsSpan(QueenDtzTableIndexTable, mapsLengthPaddedToEven).Clear();
            table[QueenDtzTableIndexTable] = FirstMapEntries;
            table[QueenDtzTableFlags] = flags;
            return table;
        });
    }

    [Test]
    public async Task Probe_DtzBlockHoldingFewerValuesThanItsSize_FailsDtzAndRanksRootMovesByWdl()
    {
        await AssertDtzProbeFailsOnCorruptedQueenDtzTable(table =>
        {
            table.AsSpan(QueenDtzTableThirdBlock, QueenDtzTableBlockLength).Clear();
            return table;
        });
    }

    [Test]
    [Arguments(0x64)]
    [Arguments(0x66)]
    public async Task Probe_PieceListWithRookOrSecondKingInsteadOfQueen_Fails(byte thirdPiece)
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenWin, table =>
        {
            table[QueenTableThirdPiece] = thirdPiece;
            return table;
        });
    }

    [Test]
    public async Task Probe_LeadingGroupOrderedAfterEveryGroup_Fails()
    {
        await AssertProbeFailsOnCorruptedQueenTable(QueenWin, table =>
        {
            table[QueenTableGroupOrder] = 0x0f;
            return table;
        });
    }

    [Test]
    [Arguments(WhitePawn, true)]
    [Arguments(BlackPawn, false)]
    public async Task Probe_GeneratedPawnTable_SucceedsOnlyWhenEverySubTableLeadsWithTheSamePawn(int blackToMoveLeadingPawn, bool expectedSuccess)
    {
        const string BlackToMoveWithoutCaptures = "8/P6P/8/8/3pp3/8/8/KQ5k b - - 0 1";
        const int EncodingsStart = 5;
        const int EncodingSize = 9;
        const int PawnFiles = 4;
        const int SubTables = 2 * PawnFiles;
        const int SubTablesStart = EncodingsStart + PawnFiles * EncodingSize + 1;
        const byte ConstantSubTable = 0x80;
        const byte Draw = 2;
        const int CompleteFileLength = 64 + 16;
        var leadingPawns = (byte)((blackToMoveLeadingPawn << 4) | WhitePawn);
        var otherPawns = (byte)(((blackToMoveLeadingPawn ^ WhitePawn ^ BlackPawn) << 4) | BlackPawn);
        ReadOnlySpan<byte> encoding = [0x00, 0x44, leadingPawns, leadingPawns, otherPawns, otherPawns, 0x66, 0x55, 0xee];
        var table = new byte[CompleteFileLength];
        ((ReadOnlySpan<byte>)[0x71, 0xe8, 0x23, 0x5d, 0x03]).CopyTo(table);
        for (var file = 0; file < PawnFiles; file++)
        {
            encoding.CopyTo(table.AsSpan(EncodingsStart + file * EncodingSize));
        }

        for (var subTable = 0; subTable < SubTables; subTable++)
        {
            table[SubTablesStart + 2 * subTable] = ConstantSubTable;
            table[SubTablesStart + 2 * subTable + 1] = Draw;
        }

        using var directory = new TempDirectory();
        directory.Write("KQPPvKPP.rtbw", table);

        using var tables = SyzygyTablebases.Load(directory.Path);

        await Assert.That(tables.WdlTableCount).IsEqualTo(1);
        await Assert.That(tables.TryProbeWdl(Fen.Parse(BlackToMoveWithoutCaptures), out _)).IsEqualTo(expectedSuccess);
    }

    [Test]
    public async Task Probe_TableEmptiedAfterLoad_FailsAndReleasesTheFile()
    {
        using var directory = new TempDirectory();
        var path = directory.Write(QueenTable, File.ReadAllBytes(Path.Combine(ThreePieceTables, QueenTable)));
        using var tables = SyzygyTablebases.Load(directory.Path);
        File.WriteAllBytes(path, []);

        var probed = tables.TryProbeWdl(Fen.Parse(QueenWin), out _);

        await Assert.That(probed).IsFalse();
        await Assert.That(() => File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None).Dispose()).ThrowsNothing();
    }

    [Test]
    public async Task Probe_TableFileOpenedWithoutSharingElsewhere_SucceedsOneSecondAfterTheFailedOpen()
    {
        using var directory = new TempDirectory();
        var path = directory.Write(QueenTable, File.ReadAllBytes(Path.Combine(ThreePieceTables, QueenTable)));
        var clock = new ManualClock();
        using var tables = SyzygyTablebases.Load(directory.Path, clock);
        var position = Fen.Parse(QueenWin);

        bool probedWhileHeld;
        using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            probedWhileHeld = tables.TryProbeWdl(position, out _);
        }

        var probedRightAfterRelease = tables.TryProbeWdl(position, out _);
        clock.AdvanceSeconds(1);
        var probedOneSecondLater = tables.TryProbeWdl(position, out var wdl);

        await Assert.That(probedWhileHeld).IsFalse();
        await Assert.That(probedRightAfterRelease).IsFalse();
        await Assert.That(probedOneSecondLater).IsTrue();
        await Assert.That(wdl).IsEqualTo(SyzygyWdl.Win);
    }

    [Test]
    public async Task Probe_CorruptedTableRepairedAfterAFailedProbe_StillFails()
    {
        using var directory = new TempDirectory();
        var intact = File.ReadAllBytes(Path.Combine(ThreePieceTables, QueenTable));
        var corrupted = (byte[])intact.Clone();
        corrupted[0] ^= 0xff;
        var path = directory.Write(QueenTable, corrupted);
        var clock = new ManualClock();
        using var tables = SyzygyTablebases.Load(directory.Path, clock);
        var position = Fen.Parse(QueenWin);

        var probedCorrupted = tables.TryProbeWdl(position, out _);
        File.WriteAllBytes(path, intact);
        clock.AdvanceSeconds(3600);
        var probedRepaired = tables.TryProbeWdl(position, out _);

        await Assert.That(probedCorrupted).IsFalse();
        await Assert.That(probedRepaired).IsFalse();
    }

    [Test]
    public async Task Probe_TablesOpenedByAProbe_HoldNoHandleToTheirFiles()
    {
        using var directory = new TempDirectory();
        var wdlPath = directory.Write(QueenTable, File.ReadAllBytes(Path.Combine(ThreePieceTables, QueenTable)));
        var dtzPath = directory.Write(QueenDtzTable, File.ReadAllBytes(Path.Combine(ThreePieceTables, QueenDtzTable)));
        using var tables = SyzygyTablebases.Load(directory.Path);

        var probed = tables.TryProbeDtz(Fen.Parse(QueenWin), out var dtz);

        await Assert.That(probed).IsTrue();
        await Assert.That(dtz).IsEqualTo(7);
        await Assert.That(() => OpenWithoutSharing(wdlPath)).ThrowsNothing();
        await Assert.That(() => OpenWithoutSharing(dtzPath)).ThrowsNothing();
        await Assert.That(tables.TryProbeDtz(Fen.Parse(QueenLoss), out var lossDtz)).IsTrue();
        await Assert.That(lossDtz).IsEqualTo(-12);
    }

    [Test]
    public async Task Probe_AfterDispose_ThrowsObjectDisposedException()
    {
        var tables = SyzygyTablebases.Load(ThreePieceTables);
        var position = Fen.Parse(QueenWin);
        tables.TryProbeWdl(position, out _);
        tables.Dispose();

        await Assert.That(() => tables.TryProbeWdl(position, out _)).Throws<ObjectDisposedException>();
        await Assert.That(() => tables.TryProbeDtz(position, out _)).Throws<ObjectDisposedException>();
        await Assert.That(() => tables.TryProbeRoot(new Game(position), useRule50: true, new SyzygyRootMove[SyzygyTablebases.MaxRootMoves], out _, out _)).Throws<ObjectDisposedException>();
        await Assert.That(tables.Dispose).ThrowsNothing();
    }

    [Test]
    public async Task Probe_FromSeveralThreadsAtOnce_MatchesSingleThreadedResults()
    {
        string expected;
        using (var tables = SyzygyTablebases.Load(ThreePieceTables))
        {
            expected = Describe(tables, ConcurrentProbeFens);
        }

        var mismatches = 0;
        for (var round = 0; round < ConcurrentProbeRounds; round++)
        {
            using var tables = SyzygyTablebases.Load(ThreePieceTables);
            RunAtOnce(() =>
            {
                if (Describe(tables, ConcurrentProbeFens) != expected)
                {
                    Interlocked.Increment(ref mismatches);
                }
            });
        }

        await Assert.That(mismatches).IsEqualTo(0);
    }

    [Test]
    public async Task Probe_SharedPositionsAndGamesFromSeveralThreadsAtOnce_MatchSingleThreadedResultsAndLeaveThemUnchanged()
    {
        var positions = ConcurrentProbeFens.Select(fen => Fen.Parse(fen)).ToArray();
        var games = positions.Select(position => new Game(position)).ToArray();
        var positionsBefore = positions.Select(position => (Fen.Format(position), position.ZobristHash)).ToArray();
        var gamesBefore = games.Select(DescribeGameState).ToArray();
        string expected;
        using (var tables = SyzygyTablebases.Load(ThreePieceTables))
        {
            expected = DescribeShared(tables, positions, games);
        }

        var mismatches = 0;
        for (var round = 0; round < ConcurrentProbeRounds; round++)
        {
            using var tables = SyzygyTablebases.Load(ThreePieceTables);
            RunAtOnce(() =>
            {
                if (DescribeShared(tables, positions, games) != expected)
                {
                    Interlocked.Increment(ref mismatches);
                }
            });
        }

        await Assert.That(mismatches).IsEqualTo(0);
        await Assert.That(positions.Select(position => (Fen.Format(position), position.ZobristHash)).ToArray()).IsEquivalentTo(positionsBefore);
        await Assert.That(games.Select(DescribeGameState).ToArray()).IsEquivalentTo(gamesBefore);
    }

    private static (int Probed, List<string> Unresolved) ProbeEveryLegalPlacement(SyzygyTablebases tables, PieceType thirdPiece)
    {
        var isPawn = thirdPiece is PieceType.WhitePawn or PieceType.BlackPawn;
        var probed = 0;
        var unresolved = new List<string>();
        for (var whiteKing = Square.a1; whiteKing <= Square.h8; whiteKing++)
        {
            for (var blackKing = Square.a1; blackKing <= Square.h8; blackKing++)
            {
                for (var third = isPawn ? Square.a2 : Square.a1; third <= (isPawn ? Square.h7 : Square.h8); third++)
                {
                    if (whiteKing == blackKing || third == whiteKing || third == blackKing)
                    {
                        continue;
                    }

                    var builder = PositionBuilder.CreateEmpty()
                        .SetPiece(whiteKing, PieceType.WhiteKing)
                        .SetPiece(blackKing, PieceType.BlackKing)
                        .SetPiece(third, thirdPiece);
                    foreach (var whiteToMove in (bool[])[true, false])
                    {
                        var position = builder.SetSideToMove(whiteToMove ? PlayerColor.White : PlayerColor.Black).Build();
                        if (position.IsSquareAttacked(whiteToMove ? blackKing : whiteKing, whiteToMove ? PlayerColor.White : PlayerColor.Black))
                        {
                            continue;
                        }

                        probed++;
                        if (!tables.TryProbeWdl(position, out _))
                        {
                            unresolved.Add(Fen.Format(position));
                        }
                    }
                }
            }
        }

        return (probed, unresolved);
    }

    private static async Task AssertProbeFailsOnCorruptedQueenTable(string fen, Func<byte[], byte[]> corrupt)
    {
        using var directory = new TempDirectory();
        directory.Write(QueenTable, corrupt(File.ReadAllBytes(Path.Combine(ThreePieceTables, QueenTable))));

        using var tables = SyzygyTablebases.Load(directory.Path);
        var position = Fen.Parse(fen);
        var before = (Fen.Format(position), position.ZobristHash);

        await Assert.That(tables.WdlTableCount).IsEqualTo(1);
        await Assert.That(tables.TryProbeWdl(position, out _)).IsFalse();
        await Assert.That((Fen.Format(position), position.ZobristHash)).IsEqualTo(before);
    }

    private static async Task AssertDtzProbeFailsOnCorruptedQueenDtzTable(Func<byte[], byte[]> corrupt)
    {
        using var directory = CopyQueenTables(QueenDtzTable, corrupt);
        using var tables = SyzygyTablebases.Load(directory.Path);

        await Assert.That(tables.DtzTableCount).IsEqualTo(1);
        foreach (var fen in (string[])[QueenWin, QueenLoss])
        {
            var game = new Game(Fen.Parse(fen));
            var before = (Fen.Format(game), game.Position.ZobristHash);

            await Assert.That(tables.TryProbeWdl(game.Position, out _)).IsTrue();
            await Assert.That(tables.TryProbeDtz(game.Position, out _)).IsFalse();
            await Assert.That(ProbeRoot(tables, game, useRule50: true, out _)).IsEqualTo(SyzygyRootTables.Wdl);
            await Assert.That((Fen.Format(game), game.Position.ZobristHash)).IsEqualTo(before);
        }
    }

    private static TempDirectory CopyQueenTables(string corruptedTable, Func<byte[], byte[]> corrupt)
    {
        var directory = new TempDirectory();
        foreach (var table in (string[])[QueenTable, QueenDtzTable])
        {
            var contents = File.ReadAllBytes(Path.Combine(ThreePieceTables, table));
            directory.Write(table, table == corruptedTable ? corrupt(contents) : contents);
        }

        return directory;
    }

    private static async Task AssertProbe(string fen, SyzygyWdl expectedWdl, int expectedDtz)
    {
        using var tables = SyzygyTablebases.Load(ThreePieceTables);
        foreach (var position in (string[])[fen, Mirror(fen)])
        {
            var parsed = Fen.Parse(position);

            await Assert.That(tables.TryProbeWdl(parsed, out var wdl)).IsTrue();
            await Assert.That(wdl).IsEqualTo(expectedWdl);
            await Assert.That(tables.TryProbeDtz(parsed, out var dtz)).IsTrue();
            await Assert.That(dtz).IsEqualTo(expectedDtz);
        }
    }

    private sealed class ManualClock : TimeProvider
    {
        private long _seconds;

        public override long TimestampFrequency => 1;

        public override long GetTimestamp() => Interlocked.Read(ref _seconds);

        public void AdvanceSeconds(long seconds) => Interlocked.Add(ref _seconds, seconds);
    }

    private static void OpenWithoutSharing(string path)
    {
        File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None).Dispose();
    }

    private static TempDirectory CopyWdlTables()
    {
        var directory = new TempDirectory();
        foreach (var file in Directory.GetFiles(ThreePieceTables, "*.rtbw"))
        {
            File.Copy(file, Path.Combine(directory.Path, Path.GetFileName(file)));
        }

        return directory;
    }

    private static SyzygyRootTables ProbeRoot(
        SyzygyTablebases tables,
        Game game,
        bool useRule50,
        out Dictionary<string, SyzygyRootMove> moves)
    {
        var rootMoves = new SyzygyRootMove[SyzygyTablebases.MaxRootMoves];
        tables.TryProbeRoot(game, useRule50, rootMoves, out var count, out var source);
        moves = rootMoves[..count].ToDictionary(rootMove => rootMove.Move.ToString());
        return source;
    }

    private static string Describe(SyzygyTablebases tables, string[] fens)
    {
        var lines = new List<string>();
        foreach (var fen in fens)
        {
            var game = new Game(Fen.Parse(fen));
            var hasWdl = tables.TryProbeWdl(game.Position, out var wdl);
            var hasDtz = tables.TryProbeDtz(game.Position, out var dtz);
            var source = ProbeRoot(tables, game, useRule50: true, out var moves);
            var rootMoves = moves.OrderBy(move => move.Key, StringComparer.Ordinal).Select(move => $"{move.Key}:{move.Value.Wdl}:{move.Value.Dtz}:{move.Value.Rank}");
            lines.Add($"{fen} {hasWdl} {wdl} {hasDtz} {dtz} {source} {string.Join(' ', rootMoves)}");
        }

        return string.Join('\n', lines);
    }

    private static string DescribeShared(SyzygyTablebases tables, Position[] positions, Game[] games)
    {
        return string.Join('\n', positions.Zip(games, (position, game) =>
        {
            var hasWdl = tables.TryProbeWdl(position, out var wdl);
            var hasDtz = tables.TryProbeDtz(position, out var dtz);
            var source = ProbeRoot(tables, game, useRule50: true, out var moves);
            var rootMoves = moves.OrderBy(move => move.Key, StringComparer.Ordinal).Select(move => $"{move.Key}:{move.Value.Wdl}:{move.Value.Dtz}:{move.Value.Rank}");
            return $"{hasWdl} {wdl} {hasDtz} {dtz} {source} {string.Join(' ', rootMoves)}";
        }));
    }

    private static (string Fen, ulong ZobristHash, string History) DescribeGameState(Game game)
    {
        return (Fen.Format(game), game.Position.ZobristHash, string.Join(' ', game.GetMoveHistory()));
    }

    private static void RunAtOnce(Action probe)
    {
        using var start = new Barrier(ConcurrentProbeThreads);
        var failures = new ConcurrentQueue<Exception>();
        var workers = Enumerable.Range(0, ConcurrentProbeThreads).Select(_ => new Thread(() =>
        {
            start.SignalAndWait();
            try
            {
                probe();
            }
            catch (Exception exception)
            {
                failures.Enqueue(exception);
            }
        })).ToArray();
        foreach (var worker in workers)
        {
            worker.Start();
        }

        foreach (var worker in workers)
        {
            worker.Join();
        }

        if (!failures.IsEmpty)
        {
            throw new AggregateException(failures);
        }
    }

    private static string Mirror(string fen)
    {
        var fields = fen.Split(' ');
        fields[0] = SwapCase(string.Join('/', fields[0].Split('/').Reverse()));
        fields[1] = fields[1] == "w" ? "b" : "w";
        fields[2] = SwapCase(fields[2]);
        if (fields[3] != "-")
        {
            fields[3] = $"{fields[3][0]}{(fields[3][1] == '3' ? '6' : '3')}";
        }

        return string.Join(' ', fields);
    }

    private static string SwapCase(string text) =>
        new(text.Select(c => char.IsUpper(c) ? char.ToLowerInvariant(c) : char.ToUpperInvariant(c)).ToArray());
}
