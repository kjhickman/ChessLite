using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class Chess960InvariantTests
{
    [Test]
    [Arguments("KingOnB1", "rk5r/pppppppp/8/8/8/8/PPPPPPPP/RK5R w - - 0 1", "a1 h1 a8 h8")]
    [Arguments("KingLandsOnRookSquare", "r3k1r1/pppppppp/8/8/8/8/PPPPPPPP/R3K1R1 w - - 0 1", "a1 g1 a8 g8")]
    [Arguments("KingStaysShort", "1r4kr/pppppppp/8/8/8/8/PPPPPPPP/1R4KR w - - 0 1", "b1 h1 b8 h8")]
    [Arguments("KingStaysLong", "r1k4r/pppppppp/8/8/8/8/PPPPPPPP/R1K4R b - - 0 1", "a1 h1 a8 h8")]
    [Arguments("RookStaysShort", "r3kr2/pppppppp/8/8/8/8/PPPPPPPP/R3KR2 w - - 0 1", "a1 f1 a8 f8")]
    [Arguments("RookStaysLong", "3rk2r/pppppppp/8/8/8/8/PPPPPPPP/3RK2R b - - 0 1", "d1 h1 d8 h8")]
    [Arguments("SwapShort", "r4kr1/pppppppp/8/8/8/8/PPPPPPPP/R4KR1 w - - 0 1", "a1 g1 a8 g8")]
    [Arguments("SwapLong", "2rk3r/pppppppp/8/8/8/8/PPPPPPPP/2RK3R b - - 0 1", "c1 h1 c8 h8")]
    [Arguments("RookLandsOnKingSquare", "r4k1r/pppppppp/8/8/8/8/PPPPPPPP/R4K1R w - - 0 1", "a1 h1 a8 h8")]
    [Arguments("ShieldedOnBothSides", "Rr1k4/8/8/8/8/8/8/rR1K4 w - - 0 1", "b1 b8")]
    [Arguments("RooksThatCaptureCastlingRooks", "r3k1r1/8/8/8/8/8/8/R3K1R1 w - - 0 1", "a1 g1 a8 g8")]
    [Arguments("PawnsAndEnPassant", "1r2k1r1/2p3p1/8/1P3P2/1p3p2/8/2P3P1/1R2K1R1 w - - 0 1", "b1 g1 b8 g8")]
    public async Task EveryLegalMove_ToDepthThreeFromChess960Position_KeepsThePositionConsistent(
        string _,
        string fen,
        string castlingRooks)
    {
        var walk = new InvariantWalk(new Game(Chess960.BuildPosition(fen, Chess960.Squares(castlingRooks))));

        walk.Walk(depth: 3);

        await Assert.That(walk.Failures).IsEmpty();
        await Assert.That(walk.Castles).IsGreaterThan(0);
    }

    [Test]
    public async Task EveryLegalMove_WhenChess960CastlesGiveCheck_KeepsThePositionConsistent()
    {
        var position = Chess960.BuildPosition("r1k4r/8/8/8/8/8/8/R2K3R b - - 0 1", Square.a1, Square.h1, Square.a8, Square.h8);
        var walk = new InvariantWalk(new Game(position));

        walk.Walk(depth: 3);

        await Assert.That(walk.Failures).IsEmpty();
        await Assert.That(walk.CastlesGivingCheck).IsGreaterThan(0);
    }

    private sealed class InvariantWalk(Game game)
    {
        private const int MaxReportedFailures = 5;

        public List<string> Failures { get; } = [];

        public int Castles { get; private set; }

        public int CastlesGivingCheck { get; private set; }

        public void Walk(int depth)
        {
            if (depth == 0 || Failures.Count >= MaxReportedFailures)
            {
                return;
            }

            var before = game.Position.Clone();
            var fen = Fen.Format(before);
            var legalMoves = new Move[Move.MaxLegalMoves];
            var tacticalMoves = new Move[Move.MaxLegalMoves];
            var quietMoves = new Move[Move.MaxLegalMoves];
            var legal = legalMoves.AsSpan(0, game.Position.WriteLegalMoves(legalMoves)).ToArray();
            var tactical = tacticalMoves.AsSpan(0, game.Position.WriteLegalTacticalMoves(tacticalMoves)).ToArray();
            var quiet = quietMoves.AsSpan(0, game.Position.WriteLegalQuietMoves(quietMoves)).ToArray();

            Expect(legal.Distinct().Count() == legal.Length, fen, "a legal move is written twice");
            Expect(!tactical.Intersect(quiet).Any(), fen, "a move is both tactical and quiet");
            Expect(tactical.Concat(quiet).ToHashSet().SetEquals(legal), fen, "tactical and quiet moves do not add up to the legal moves");
            Expect(game.Position.HasAnyLegalMove() == legal.Length > 0, fen, "HasAnyLegalMove disagrees with the legal moves");

            foreach (var move in legal)
            {
                var label = $"{fen} {move.From}{move.To} {move.SpecialMoveType}";
                var givesCheck = game.Position.GivesCheck(move);
                if (move.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle)
                {
                    Castles++;
                    CastlesGivingCheck += givesCheck ? 1 : 0;
                }

                var replay = new Game(before, historyCapacity: 1);
                var made = replay.TryMakeMove(move);
                var replayDelta = made ? MoveDelta.From(replay.LastMove) : MoveDelta.Empty;
                Expect(made, label, "TryMakeMove rejects the generated move");

                game.MakeMoveUnchecked(move);
                var delta = MoveDelta.From(game.LastMove);
                var after = game.Position;
                var mover = after.SideToMove == PlayerColor.White ? after.BlackKing : after.WhiteKing;
                Expect(DescribeDifference(after, after.ToBuilder().Build()), label, "differs from a position built from scratch");
                Expect(DescribeDifference(replay.Position, after), label, "TryMakeMove lands in another position");
                Expect(replayDelta == delta, label, "TryMakeMove reports another delta");
                Expect(DescribeDeltaDifference(before, delta, after), label, "delta does not turn the old board into the new one");
                Expect(game.Position.IsInCheck() == givesCheck, label, $"GivesCheck is {givesCheck}");
                Expect(
                    !AttackGeneration.IsSquareAttacked(after, mover.GetFirstSquare(), after.SideToMove),
                    label,
                    "leaves the mover's king attacked");

                Walk(depth - 1);

                var undoDelta = MoveDelta.From(game.LastMove).Reverse();
                game.UndoMove();
                Expect(undoDelta.Removed == delta.Added && undoDelta.Added == delta.Removed, label, "undo delta is not the reverse");
                Expect(DescribeDifference(game.Position, before), label, "undo does not restore the position");
            }
        }

        private void Expect(bool holds, string label, string failure)
        {
            if (!holds && Failures.Count < MaxReportedFailures)
            {
                Failures.Add($"{label}: {failure}");
            }
        }

        private void Expect(string? difference, string label, string failure)
        {
            Expect(difference is null, label, $"{failure} ({difference})");
        }

        private static string? DescribeDeltaDifference(Position before, MoveDelta delta, Position after)
        {
            var board = new PieceType[64];
            for (var square = Square.a1; square <= Square.h8; square++)
            {
                board[(int)square] = before.PieceAt(square);
            }

            foreach (var (square, piece) in delta.Removed)
            {
                if (board[(int)square] != piece)
                {
                    return $"removes {piece} from {square}, which holds {board[(int)square]}";
                }

                board[(int)square] = PieceType.None;
            }

            foreach (var (square, piece) in delta.Added)
            {
                if (board[(int)square] != PieceType.None)
                {
                    return $"adds {piece} to {square}, which holds {board[(int)square]}";
                }

                board[(int)square] = piece;
            }

            for (var square = Square.a1; square <= Square.h8; square++)
            {
                if (board[(int)square] != after.PieceAt(square))
                {
                    return $"{square} holds {after.PieceAt(square)}, the delta gives {board[(int)square]}";
                }
            }

            return null;
        }

        private static string? DescribeDifference(Position actual, Position expected)
        {
            foreach (var piece in Enum.GetValues<PieceType>())
            {
                if (piece != PieceType.None && actual.GetPieceBitboard(piece) != expected.GetPieceBitboard(piece))
                {
                    return $"{piece} bitboard";
                }
            }

            for (var square = Square.a1; square <= Square.h8; square++)
            {
                if (actual.PieceAt(square) != expected.PieceAt(square))
                {
                    return $"piece at {square}";
                }
            }

            if (actual.WhitePieces != expected.WhitePieces || actual.BlackPieces != expected.BlackPieces || actual.AllPieces != expected.AllPieces)
            {
                return "occupancy";
            }

            if (actual.CastlingRights != expected.CastlingRights
                || actual.WhiteKingsideRook != expected.WhiteKingsideRook
                || actual.WhiteQueensideRook != expected.WhiteQueensideRook
                || actual.BlackKingsideRook != expected.BlackKingsideRook
                || actual.BlackQueensideRook != expected.BlackQueensideRook)
            {
                return "castling rights or rooks";
            }

            if (actual.ZobristHash != expected.ZobristHash)
            {
                return "ZobristHash";
            }

            if (actual.PawnKey != expected.PawnKey)
            {
                return "PawnKey";
            }

            if (actual.SideToMove != expected.SideToMove
                || actual.EnPassantTarget != expected.EnPassantTarget
                || actual.HalfmoveClock != expected.HalfmoveClock
                || actual.FullmoveNumber != expected.FullmoveNumber)
            {
                return "side to move, en passant target, or move counters";
            }

            return null;
        }
    }
}
