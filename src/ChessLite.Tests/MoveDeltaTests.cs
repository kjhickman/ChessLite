using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class MoveDeltaTests
{
    private const string WhiteEnPassantFen = "4k3/8/8/3Pp3/8/8/8/4K3 w - e6 0 1";
    private const string BlackEnPassantFen = "4k3/8/8/8/3pP3/8/8/4K3 b - e3 0 1";
    private const string WhiteCastlingFen = "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1";
    private const string BlackCastlingFen = "r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 1";
    private const string CaptureFen = "4k3/8/8/4n3/3B4/8/8/4K3 w - - 0 1";
    private const string RepetitionFen = "4k1n1/8/8/8/8/8/8/1N2K3 w - - 0 1";

    private static readonly Move[] RepetitionCycle =
    [
        Move.CreateQuiet(Square.b1, Square.d2, PieceType.WhiteKnight),
        Move.CreateQuiet(Square.g8, Square.f6, PieceType.BlackKnight),
        Move.CreateQuiet(Square.d2, Square.b1, PieceType.WhiteKnight),
        Move.CreateQuiet(Square.f6, Square.g8, PieceType.BlackKnight),
    ];

    [Test]
    [Arguments(KnownFens.Initial, "g1f3", "g1 WhiteKnight", "f3 WhiteKnight")]
    [Arguments(WhiteCastlingFen, "e1f1", "e1 WhiteKing", "f1 WhiteKing")]
    [Arguments(KnownFens.Initial, "e2e4", "e2 WhitePawn", "e4 WhitePawn")]
    [Arguments(CaptureFen, "d4e5", "d4 WhiteBishop, e5 BlackKnight", "e5 WhiteBishop")]
    [Arguments(WhiteEnPassantFen, "d5e6", "d5 WhitePawn, e5 BlackPawn", "e6 WhitePawn")]
    [Arguments(BlackEnPassantFen, "d4e3", "d4 BlackPawn, e4 WhitePawn", "e3 BlackPawn")]
    [Arguments(WhiteCastlingFen, "e1g1", "e1 WhiteKing, h1 WhiteRook", "g1 WhiteKing, f1 WhiteRook")]
    [Arguments(WhiteCastlingFen, "e1c1", "e1 WhiteKing, a1 WhiteRook", "c1 WhiteKing, d1 WhiteRook")]
    [Arguments(BlackCastlingFen, "e8g8", "e8 BlackKing, h8 BlackRook", "g8 BlackKing, f8 BlackRook")]
    [Arguments(BlackCastlingFen, "e8c8", "e8 BlackKing, a8 BlackRook", "c8 BlackKing, d8 BlackRook")]
    public Task MakeUciMove_AndUndo_ReportOrderedPieceChanges(string fen, string uci, string removed, string added) =>
        AssertMakeAndUndo(fen, uci, removed, added);

    [Test]
    [Arguments("n", PieceType.WhiteKnight, PieceType.BlackKnight)]
    [Arguments("b", PieceType.WhiteBishop, PieceType.BlackBishop)]
    [Arguments("r", PieceType.WhiteRook, PieceType.BlackRook)]
    [Arguments("q", PieceType.WhiteQueen, PieceType.BlackQueen)]
    public async Task MakeUciMove_Promotion_ReportsPawnAndPromotedPiece(string suffix, PieceType whitePiece, PieceType blackPiece)
    {
        const string whiteFen = "k6r/6P1/8/8/8/8/8/4K3 w - - 0 1";
        const string blackFen = "4k3/8/8/8/8/8/6p1/K6R b - - 0 1";

        await AssertMakeAndUndo(whiteFen, $"g7g8{suffix}", "g7 WhitePawn", $"g8 {whitePiece}");
        await AssertMakeAndUndo(whiteFen, $"g7h8{suffix}", "g7 WhitePawn, h8 BlackRook", $"h8 {whitePiece}");
        await AssertMakeAndUndo(blackFen, $"g2g1{suffix}", "g2 BlackPawn", $"g1 {blackPiece}");
        await AssertMakeAndUndo(blackFen, $"g2h1{suffix}", "g2 BlackPawn, h1 WhiteRook", $"h1 {blackPiece}");
    }

    [Test]
    public async Task TryMakeMove_QuietDoublePush_ResolvesBeforeComputingDelta()
    {
        var game = new Game();

        var made = game.TryMakeMove(Move.CreateQuiet(Square.e2, Square.e4, PieceType.WhitePawn));
        var delta = made ? MoveDelta.From(game.LastMove) : MoveDelta.Empty;

        await Assert.That(made).IsTrue();
        await Assert.That(Describe(delta)).IsEqualTo(("e2 WhitePawn", "e4 WhitePawn"));
        await Assert.That(game.Position.EnPassantTarget).IsEqualTo(Square.e3);
        await Assert.That(game.GetMoveHistory().Single().SpecialMoveType).IsEqualTo(SpecialMoveType.DoublePawnPush);
    }

    [Test]
    [Arguments(WhiteCastlingFen, Square.e1, Square.g1, PieceType.WhiteKing, "e1 WhiteKing, h1 WhiteRook", "g1 WhiteKing, f1 WhiteRook")]
    [Arguments(WhiteEnPassantFen, Square.d5, Square.e6, PieceType.WhitePawn, "d5 WhitePawn, e5 BlackPawn", "e6 WhitePawn")]
    public async Task TryMakeMove_QuietSpecialMove_ReportsCanonicalPieceChanges(string fen, Square from, Square to, PieceType mover, string removed, string added)
    {
        var game = new Game(Fen.Parse(fen));

        var made = game.TryMakeMove(Move.CreateQuiet(from, to, mover));
        var delta = made ? MoveDelta.From(game.LastMove) : MoveDelta.Empty;

        await Assert.That(made).IsTrue();
        await Assert.That(Describe(delta)).IsEqualTo((removed, added));
    }

    [Test]
    public async Task TryMakeMove_IllegalMove_ReturnsEmptyDeltaWithoutChangingGame()
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        var delta = MoveDelta.From(game.LastMove);
        var before = Fen.Format(game);
        var beforeHash = game.Position.ZobristHash;
        var beforeMove = game.GetMoveHistory().Single();
        var illegal = Move.CreateQuiet(Square.e7, Square.e4, PieceType.BlackPawn);

        var made = game.TryMakeMove(illegal);
        delta = made ? MoveDelta.From(game.LastMove) : MoveDelta.Empty;
        await Assert.That(made).IsFalse();
        await Assert.That(delta).IsEqualTo(MoveDelta.Empty);
        var made2 = game.TryMakeMove(Move.NullMove);
        delta = made2 ? MoveDelta.From(game.LastMove) : MoveDelta.Empty;
        await Assert.That(made2).IsFalse();
        await Assert.That(delta).IsEqualTo(MoveDelta.Empty);
        await Assert.That(Assert.Throws<ArgumentException>(() => game.MakeMove(illegal))).IsNotNull();
        await Assert.That(Fen.Format(game)).IsEqualTo(before);
        await Assert.That(game.Position.ZobristHash).IsEqualTo(beforeHash);
        await Assert.That(game.GetMoveHistory().Single()).IsEqualTo(beforeMove);
    }

    [Test]
    [Arguments("e7e4", true)]
    [Arguments("e4", false)]
    public async Task MakeNotationMove_IllegalMove_ThrowsWithoutChangingGame(string notation, bool isUci)
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        var before = Fen.Format(game);
        var beforeHash = game.Position.ZobristHash;
        var beforeMove = game.GetMoveHistory().Single();

        if (isUci)
        {
            await Assert.That(Assert.Throws<ArgumentException>(() => game.MakeUciMove(notation))).IsNotNull();
        }
        else
        {
            await Assert.That(Assert.Throws<ArgumentException>(() => game.MakeSanMove(notation))).IsNotNull();
        }

        await Assert.That(Fen.Format(game)).IsEqualTo(before);
        await Assert.That(game.Position.ZobristHash).IsEqualTo(beforeHash);
        await Assert.That(game.GetMoveHistory().Single()).IsEqualTo(beforeMove);
    }

    [Test]
    public async Task MakeSanMove_Castling_ReportsKingAndRookChanges()
    {
        var game = new Game(Fen.Parse(WhiteCastlingFen));

        game.MakeSanMove("O-O");
        var delta = MoveDelta.From(game.LastMove);

        await Assert.That(Describe(delta)).IsEqualTo(("e1 WhiteKing, h1 WhiteRook", "g1 WhiteKing, f1 WhiteRook"));
        await Assert.That(game.Position.PieceAt(Square.g1)).IsEqualTo(PieceType.WhiteKing);
        await Assert.That(game.Position.PieceAt(Square.f1)).IsEqualTo(PieceType.WhiteRook);
    }

    [Test]
    [Arguments("4k3/8/8/8/8/8/8/5KR1 w - - 0 1", Square.f1, Square.g1, "f1 WhiteKing, g1 WhiteRook", "g1 WhiteKing, f1 WhiteRook")]
    [Arguments("4k3/8/8/8/8/8/8/R1K5 w - - 0 1", Square.c1, Square.a1, "c1 WhiteKing, a1 WhiteRook", "c1 WhiteKing, d1 WhiteRook")]
    [Arguments("4kr2/8/8/8/8/8/8/4K3 b - - 0 1", Square.e8, Square.f8, "e8 BlackKing, f8 BlackRook", "g8 BlackKing, f8 BlackRook")]
    [Arguments("4k1r1/8/8/8/8/8/8/4K3 b - - 0 1", Square.e8, Square.g8, "e8 BlackKing, g8 BlackRook", "g8 BlackKing, f8 BlackRook")]
    public async Task MakeMoveUnchecked_OverlappingChess960Castle_ReportsDeltaThatAppliesRemovedBeforeAdded(
        string fen,
        Square king,
        Square rook,
        string removed,
        string added)
    {
        var game = new Game(Chess960.BuildPosition(fen, rook));
        var board = new IncrementalBoard(game.Position);

        game.MakeMoveUnchecked(Move.CreateCastle(king, rook));
        var delta = MoveDelta.From(game.LastMove);
        board.Apply(delta);

        await Assert.That(Describe(delta)).IsEqualTo((removed, added));
        board.Verify(game.Position);

        var undoDelta = MoveDelta.From(game.LastMove).Reverse();
        game.UndoMove();
        board.Apply(undoDelta);

        await Assert.That(Describe(undoDelta)).IsEqualTo((added, removed));
        board.Verify(game.Position);
    }

    [Test]
    public async Task MakeNullMove_InCheck_ThrowsWithoutChangingGame()
    {
        const string fen = "4r1k1/8/8/8/8/8/8/4K3 w - - 0 1";
        var game = new Game(Fen.Parse(fen));

        await Assert.That(Assert.Throws<InvalidOperationException>(() => game.MakeNullMove())).IsNotNull();
        await Assert.That(Fen.Format(game)).IsEqualTo(fen);
        await Assert.That(game.GetMoveHistory()).IsEmpty();
    }

    [Test]
    public async Task UndoMove_EmptyHistory_ThrowsWithoutChangingGame()
    {
        var game = new Game();

        await Assert.That(Assert.Throws<InvalidOperationException>(() => game.UndoMove())).IsNotNull();
        await Assert.That(Fen.Format(game)).IsEqualTo(KnownFens.Initial);

        game.MakeMove(Move.CreateQuiet(Square.g1, Square.f3, PieceType.WhiteKnight));
        var delta = MoveDelta.From(game.LastMove);
        var undoDelta = MoveDelta.From(game.LastMove).Reverse();
        game.UndoMove();
        await Assert.That(undoDelta.Removed).IsEqualTo(delta.Added);
        await Assert.That(undoDelta.Added).IsEqualTo(delta.Removed);
        await Assert.That(Fen.Format(game)).IsEqualTo(KnownFens.Initial);
    }

    [Test]
    public async Task UndoMove_MixedRealAndNullHistory_ReversesEachPly()
    {
        var game = new Game();
        game.MakeUciMove("e2e4");
        var afterPush = Fen.Format(game);
        game.MakeNullMove();
        var firstNull = MoveDelta.From(game.LastMove);
        var afterFirstNull = Fen.Format(game);
        game.MakeMove(Move.CreateQuiet(Square.g1, Square.f3, PieceType.WhiteKnight));
        var knight = MoveDelta.From(game.LastMove);
        var afterKnight = Fen.Format(game);
        game.MakeNullMoveUnchecked();
        var secondNull = MoveDelta.From(game.LastMove);

        await Assert.That(firstNull.IsEmpty).IsTrue();
        await Assert.That(secondNull.IsEmpty).IsTrue();
        await Assert.That(game.Position.SideToMove).IsEqualTo(PlayerColor.White);

        var undoSecondNull = MoveDelta.From(game.LastMove).Reverse();
        game.UndoMove();
        await Assert.That(Describe(undoSecondNull)).IsEqualTo(("", ""));
        await Assert.That(Fen.Format(game)).IsEqualTo(afterKnight);
        var undoKnight = MoveDelta.From(game.LastMove).Reverse();
        game.UndoMove();
        await Assert.That(undoKnight.Removed).IsEqualTo(knight.Added);
        await Assert.That(undoKnight.Added).IsEqualTo(knight.Removed);
        await Assert.That(Fen.Format(game)).IsEqualTo(afterFirstNull);
        var undoFirstNull = MoveDelta.From(game.LastMove).Reverse();
        game.UndoMove();
        await Assert.That(undoFirstNull).IsEqualTo(MoveDelta.Empty);
        await Assert.That(Fen.Format(game)).IsEqualTo(afterPush);
        var undoPush = MoveDelta.From(game.LastMove).Reverse();
        game.UndoMove();
        await Assert.That(Describe(undoPush)).IsEqualTo(("e4 WhitePawn", "e2 WhitePawn"));
        await Assert.That(Fen.Format(game)).IsEqualTo(KnownFens.Initial);
        await Assert.That(game.GetMoveHistory()).IsEmpty();
    }

    [Test]
    public async Task MoveDelta_DefaultValues_AreEmpty()
    {
        var (square, pieceType) = default(SquarePiece);
        var (removed, added) = default(MoveDelta);

        await Assert.That(square).IsEqualTo(Square.None);
        await Assert.That(pieceType).IsEqualTo(PieceType.None);
        await Assert.That(default(SquarePieceList) == SquarePieceList.Empty).IsTrue();
        await Assert.That(default(MoveDelta) == MoveDelta.Empty).IsTrue();
        await Assert.That(MoveDelta.Empty.IsEmpty).IsTrue();
        await Assert.That(removed.Count).IsEqualTo(0);
        await Assert.That(added.Count).IsEqualTo(0);
        await Assert.That(SquarePieceList.Empty.GetEnumerator().MoveNext()).IsFalse();
        await Assert.That(default(SquarePieceList.Enumerator).MoveNext()).IsFalse();
    }

    [Test]
    public async Task SquarePieceList_IndexAndForeach_ReadEntriesInTheSameOrder()
    {
        var game = new Game(Fen.Parse(CaptureFen));
        game.MakeUciMove("d4e5");
        var delta = MoveDelta.From(game.LastMove);
        var removed = delta.Removed;
        var entries = new List<SquarePiece>();

        foreach (var entry in removed)
        {
            entries.Add(entry);
        }

        await Assert.That(entries.SequenceEqual([removed[0], removed[1]])).IsTrue();

        var enumerator = removed.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.MoveNext()).IsFalse();
        await Assert.That(enumerator.MoveNext()).IsFalse();

        await Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => _ = removed[-1])).IsNotNull();
        await Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => _ = removed[removed.Count])).IsNotNull();
        await Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => _ = SquarePieceList.Empty[0])).IsNotNull();
    }

    [Test]
    public async Task MoveDelta_ValueSemantics_CompareAndDescribePieceChanges()
    {
        var game = new Game(Fen.Parse(CaptureFen));
        game.MakeUciMove("d4e5");
        var first = MoveDelta.From(game.LastMove);
        var undo = MoveDelta.From(game.LastMove).Reverse();
        game.UndoMove();
        game.MakeUciMove("d4e5");
        var second = MoveDelta.From(game.LastMove);

        await Assert.That(first.IsEmpty).IsFalse();
        await Assert.That(first == second && first.Equals((object)second)).IsTrue();
        await Assert.That(first != undo && first.GetHashCode() == second.GetHashCode()).IsTrue();
        await Assert.That(first.Removed == second.Removed && first.Removed != first.Added).IsTrue();
        await Assert.That(first.Removed.Equals((object)second.Removed)).IsTrue();
        await Assert.That(first.Removed.GetHashCode()).IsEqualTo(second.Removed.GetHashCode());
        await Assert.That(first.Removed[0] == second.Removed[0] && first.Removed[0] != first.Removed[1]).IsTrue();
        await Assert.That(first.Removed[0].Equals((object)second.Removed[0])).IsTrue();
        await Assert.That(first.Removed[0].GetHashCode()).IsEqualTo(second.Removed[0].GetHashCode());
        await Assert.That(first.Removed[0].ToString()).IsEqualTo("d4: WhiteBishop");
        await Assert.That(first.Removed.ToString()).IsEqualTo("[d4: WhiteBishop, e5: BlackKnight]");
        await Assert.That(first.ToString()).IsEqualTo("Removed: [d4: WhiteBishop, e5: BlackKnight], Added: [e5: WhiteBishop]");
    }

    [Test]
    [Arguments(KnownFens.Initial, 3, 8902)]
    [Arguments(KnownFens.Kiwipete, 3, 97862)]
    [Arguments(KnownFens.CpwPosition3, 4, 43238)]
    [Arguments(KnownFens.CpwPosition4, 3, 9467)]
    [Arguments(KnownFens.CpwPosition5, 3, 62379)]
    [Arguments(KnownFens.CpwPosition6, 3, 89890)]
    public async Task MoveDelta_PerftTrees_KeepBoardAndEvaluationInSync(string fen, int depth, int expectedNodes)
    {
        var game = new Game(Fen.Parse(fen), historyCapacity: depth);
        var board = new IncrementalBoard(game.Position);

        var nodes = CountNodes(game, board, depth);

        await Assert.That(nodes).IsEqualTo(expectedNodes);
        await Assert.That(Fen.Format(game)).IsEqualTo(fen);
        await Assert.That(game.GetMoveHistory()).IsEmpty();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MoveDelta_MakeConsumeAndUndoWithReservedHistory_DoesNotAllocate(bool nullMoves)
    {
        const int plyCount = 600;
        var game = new Game(Fen.Parse(RepetitionFen), historyCapacity: plyCount);
        var cycleChecksum = MakeConsumeAndUndo(game, RepetitionCycle.Length, nullMoves);
        var checksum = 0;

        var bytes = Allocations.FewestBytesPerRun(callsPerRun: 1, () => checksum = MakeConsumeAndUndo(game, plyCount, nullMoves));

        await Assert.That(bytes).IsEqualTo(0);
        await Assert.That(checksum).IsEqualTo(cycleChecksum * (plyCount / RepetitionCycle.Length));
        await Assert.That(checksum == 0).IsEqualTo(nullMoves);
        await Assert.That(Fen.Format(game)).IsEqualTo(RepetitionFen);
        await Assert.That(game.GetMoveHistory()).IsEmpty();
    }

    private static async Task AssertMakeAndUndo(string fen, string uci, string removed, string added)
    {
        var game = new Game(Fen.Parse(fen));

        game.MakeUciMove(uci);
        var delta = MoveDelta.From(game.LastMove);
        await Assert.That(Describe(delta)).IsEqualTo((removed, added));

        var undoDelta = MoveDelta.From(game.LastMove).Reverse();
        game.UndoMove();
        await Assert.That(Describe(undoDelta)).IsEqualTo((added, removed));
        await Assert.That(Fen.Format(game)).IsEqualTo(fen);
    }

    private static (string Removed, string Added) Describe(MoveDelta delta) => delta switch
    {
        ([], []) => ("", ""),
        ([var r0], [var a0]) => (Describe(r0), Describe(a0)),
        ([var r0, var r1], [var a0]) => ($"{Describe(r0)}, {Describe(r1)}", Describe(a0)),
        ([var r0], [var a0, var a1]) => (Describe(r0), $"{Describe(a0)}, {Describe(a1)}"),
        ([var r0, var r1], [var a0, var a1]) => ($"{Describe(r0)}, {Describe(r1)}", $"{Describe(a0)}, {Describe(a1)}"),
        _ => throw new InvalidOperationException($"Unexpected delta shape. {delta}"),
    };

    private static string Describe(SquarePiece entry)
    {
        var (square, piece) = entry;
        return $"{square} {piece}";
    }

    private static int MakeConsumeAndUndo(Game game, int plies, bool nullMoves)
    {
        var checksum = 0;
        for (var i = 0; i < plies; i++)
        {
            MoveDelta delta;
            if (nullMoves)
            {
                game.MakeNullMoveUnchecked();
                delta = MoveDelta.From(game.LastMove);
            }
            else
            {
                game.MakeMoveUnchecked(RepetitionCycle[i % RepetitionCycle.Length]);
                delta = MoveDelta.From(game.LastMove);
            }

            checksum += Consume(delta);
        }

        for (var i = 0; i < plies; i++)
        {
            var delta = MoveDelta.From(game.LastMove).Reverse();
            game.UndoMove();
            checksum += Consume(delta);
        }

        return checksum;
    }

    private static int Consume(MoveDelta delta)
    {
        var (removed, added) = delta;
        var checksum = 0;
        foreach (var (square, piece) in removed)
        {
            checksum += (int)square + (int)piece;
        }

        foreach (var (square, piece) in added)
        {
            checksum += (int)square + (int)piece;
        }

        return checksum;
    }

    private static int CountNodes(Game game, IncrementalBoard board, int depth)
    {
        if (depth == 0)
        {
            return 1;
        }

        Span<Move> moves = stackalloc Move[Move.MaxLegalMoves];
        var moveCount = game.WriteLegalMoves(moves);
        var nodes = 0;
        foreach (var move in moves[..moveCount])
        {
            game.MakeMoveUnchecked(move);
            var makeDelta = MoveDelta.From(game.LastMove);
            board.Apply(makeDelta);
            board.Verify(game.Position);
            nodes += CountNodes(game, board, depth - 1);

            var undoDelta = MoveDelta.From(game.LastMove).Reverse();
            game.UndoMove();
            if (undoDelta.Removed != makeDelta.Added || undoDelta.Added != makeDelta.Removed)
            {
                throw new InvalidOperationException($"Undo of {move} did not reverse {makeDelta}. Got {undoDelta}.");
            }

            board.Apply(undoDelta);
            board.Verify(game.Position);
        }

        return nodes;
    }

    private sealed class IncrementalBoard
    {
        private readonly PieceType[] _pieces = new PieceType[64];
        private Evaluation _evaluation;

        internal IncrementalBoard(Position position)
        {
            for (var i = 0; i < _pieces.Length; i++)
            {
                var square = (Square)i;
                var piece = position.PieceAt(square);
                _pieces[i] = piece;
                if (piece != PieceType.None)
                {
                    _evaluation += Evaluation.At(square, piece);
                }
            }
        }

        internal void Apply(MoveDelta delta)
        {
            foreach (var (square, piece) in delta.Removed)
            {
                ref var existing = ref _pieces[(int)square];
                if (piece == PieceType.None || existing != piece)
                {
                    throw new InvalidOperationException($"Cannot remove {piece} from {square}. Found {existing}. {delta}");
                }

                existing = PieceType.None;
                _evaluation -= Evaluation.At(square, piece);
            }

            foreach (var (square, piece) in delta.Added)
            {
                ref var existing = ref _pieces[(int)square];
                if (piece == PieceType.None || existing != PieceType.None)
                {
                    throw new InvalidOperationException($"Cannot add {piece} to {square}. Found {existing}. {delta}");
                }

                existing = piece;
                _evaluation += Evaluation.At(square, piece);
            }
        }

        internal void Verify(Position position)
        {
            Span<Bitboard> rebuilt = stackalloc Bitboard[(int)PieceType.BlackKing + 1];
            rebuilt.Clear();
            Evaluation fresh = default;
            for (var i = 0; i < _pieces.Length; i++)
            {
                var square = (Square)i;
                var mirrorPiece = _pieces[i];
                var piece = position.PieceAt(square);
                if (mirrorPiece != piece)
                {
                    throw new InvalidOperationException($"Mirror has {mirrorPiece} at {square}. Expected {piece}. {Fen.Format(position)}");
                }

                if (piece != PieceType.None)
                {
                    fresh += Evaluation.At(square, piece);
                    rebuilt[(int)mirrorPiece] |= square.ToMask();
                }
            }

            Bitboard white = 0;
            Bitboard black = 0;
            for (var i = (int)PieceType.WhitePawn; i <= (int)PieceType.BlackKing; i++)
            {
                var piece = (PieceType)i;
                var mask = rebuilt[i];
                if (mask != position.GetPieceBitboard(piece))
                {
                    throw new InvalidOperationException($"Mirror bitboard for {piece} differs from the position. {Fen.Format(position)}");
                }

                if (piece.IsWhite())
                {
                    white |= mask;
                }
                else
                {
                    black |= mask;
                }
            }

            if (white != position.WhitePieces || black != position.BlackPieces || (white | black) != position.AllPieces)
            {
                throw new InvalidOperationException($"Mirror occupancy differs from the position. {Fen.Format(position)}");
            }

            if (_evaluation != fresh)
            {
                throw new InvalidOperationException($"Incremental score {_evaluation} differs from fresh score {fresh}. {Fen.Format(position)}");
            }
        }
    }

    private readonly record struct Evaluation(int Middlegame, int Endgame, int Phase)
    {
        internal static Evaluation At(Square square, PieceType piece)
        {
            var white = piece.IsWhite();
            var kind = white ? (int)piece : (int)piece - (int)PieceType.WhiteKing;
            var rank = white ? square.GetRank() : 7 - square.GetRank();
            var file = square.GetFile();
            var sign = white ? 1 : -1;
            var phase = (PieceType)kind switch
            {
                PieceType.WhiteKnight or PieceType.WhiteBishop => 1,
                PieceType.WhiteRook => 2,
                PieceType.WhiteQueen => 4,
                _ => 0,
            };

            return new Evaluation(sign * (kind * 100 + rank * 9 + file * 2), sign * (kind * 93 + rank * 3 - file * 7), phase);
        }

        public static Evaluation operator +(Evaluation left, Evaluation right) =>
            new(left.Middlegame + right.Middlegame, left.Endgame + right.Endgame, left.Phase + right.Phase);

        public static Evaluation operator -(Evaluation left, Evaluation right) =>
            new(left.Middlegame - right.Middlegame, left.Endgame - right.Endgame, left.Phase - right.Phase);
    }
}
