using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class ReferenceNotationTests
{
    [Test]
    [MethodDataSource(typeof(NotationCase), nameof(NotationCase.All))]
    public async Task Format_ReferenceGame_MatchesFenAfterEveryPly(NotationCase reference)
    {
        var initial = ParseFen(reference.InitialFen, reference.Label);
        await Assert.That(Fen.Format(initial)).IsEqualTo(reference.InitialFen).Because(reference.Label);
        var game = new Game(initial);
        await Assert.That(Fen.Format(game)).IsEqualTo(reference.InitialFen).Because(reference.Label);

        foreach (var ply in reference.Plies)
        {
            game.MakeMoveUnchecked(await FindMove(game, ply));
            await Assert.That(Fen.Format(game)).IsEqualTo(ply.AfterFen).Because(ply.Label);
            var parsed = ParseFen(ply.AfterFen, ply.Label);
            await Assert.That(Fen.Format(parsed)).IsEqualTo(ply.AfterFen).Because(ply.Label);
            await Assert.That(FenState(parsed)).IsEqualTo(FenState(game.Position)).Because(ply.Label);
        }
    }

    [Test]
    [MethodDataSource(typeof(NotationCase), nameof(NotationCase.All))]
    public async Task TryParseSanMove_ReferencePly_MatchesSanAndBothUciModes(NotationCase reference)
    {
        var game = new Game(ParseFen(reference.InitialFen, reference.Label));
        foreach (var ply in reference.Plies)
        {
            var move = await FindMove(game, ply);
            await Assert.That(San.Format(game.Position, move)).IsEqualTo(ply.San).Because(ply.Label);
            await Assert.That(game.Position.TryParseSanMove(ply.San, out var sanMove)).IsTrue().Because(ply.Label);
            await Assert.That(sanMove).IsEqualTo(move).Because(ply.Label);
            await AssertUci(game.Position, move, ply);
            game.MakeMoveUnchecked(move);
        }
    }

    [Test]
    [MethodDataSource(typeof(NotationCase), nameof(NotationCase.All))]
    public async Task Parse_ReferencePgn_MatchesReferenceRecord(NotationCase reference)
    {
        try
        {
            var record = Pgn.Parse(reference.Pgn);
            await AssertRecord(record, reference);

            using var text = new StringReader(Pgn.Format(record));
            var entries = Pgn.ReadGames(text).ToArray();
            await Assert.That(entries.Length).IsEqualTo(1).Because(reference.Label);
            await AssertRecord(entries[0].Parse(), reference);
        }
        catch (Exception error) when (error is ArgumentException or PositionValidationException or NotSupportedException)
        {
            throw new InvalidOperationException($"{reference.Label}: {error.Message}", error);
        }
    }

    private static Position ParseFen(string fen, string label)
    {
        try
        {
            return Fen.Parse(fen);
        }
        catch (Exception error) when (error is ArgumentException or PositionValidationException)
        {
            throw new InvalidOperationException($"{label}: cannot parse '{fen}': {error.Message}", error);
        }
    }

    private static async Task<Move> FindMove(Game game, NotationPly ply)
    {
        var matches = game.Position.GetLegalMoves().Where(move => MoveKey.FromMove(move) == ply.Key).ToArray();
        await Assert.That(matches.Length).IsEqualTo(1).Because($"{ply.Label} ({ply.Uci960})");
        return matches[0];
    }

    private static (string Pieces, string CastlingRooks, PlayerColor SideToMove, Square EnPassant,
        int HalfmoveClock, int FullmoveNumber) FenState(Position position) =>
        (string.Join(' ', position.EnumeratePieces()), Chess960.CastlingRooks(position), position.SideToMove,
            position.EnPassantTarget, position.HalfmoveClock, position.FullmoveNumber);

    private static async Task AssertUci(Position position, Move move, NotationPly ply)
    {
        await Assert.That(Uci.Format(move, chess960: false)).IsEqualTo(ply.Uci).Because(ply.Label);
        await Assert.That(Uci.Format(move, chess960: true)).IsEqualTo(ply.Uci960).Because(ply.Label);
        await Assert.That(position.TryParseUciMove(ply.Uci960, chess960: true, out var rookUciMove)).IsTrue().Because(ply.Label);
        await Assert.That(rookUciMove).IsEqualTo(move).Because(ply.Label);

        var standardIdentifiesMove = position.TryParseUciMove(ply.Uci, chess960: false, out var standardUciMove)
            && standardUciMove == move;
        await Assert.That(standardIdentifiesMove).IsEqualTo(ply.CanReadStandardUci).Because(ply.Label);
    }

    private static async Task AssertRecord(PgnRecord record, NotationCase reference)
    {
        await Assert.That(record.Result).IsEqualTo(reference.Result).Because(reference.Label);
        await Assert.That(record.Headers.Count).IsEqualTo(reference.Headers.Count).Because(reference.Label);
        foreach (var (tag, value) in reference.Headers)
        {
            await Assert.That(record.Headers.GetValueOrDefault(tag)).IsEqualTo(value).Because($"{reference.Label} tag {tag}");
        }

        await Assert.That(Fen.Format(record.InitialPosition)).IsEqualTo(reference.InitialFen).Because(reference.Label);
        await Assert.That(record.Mainline.Count).IsEqualTo(reference.Plies.Count).Because(reference.Label);
        await Assert.That(record.Comments.Count).IsEqualTo(reference.Plies.Count).Because(reference.Label);
        foreach (var (index, ply) in reference.Plies.Index())
        {
            await Assert.That(MoveKey.FromMove(record.Mainline[index])).IsEqualTo(ply.Key).Because(ply.Label);
            await Assert.That(record.Comments[index]).IsEqualTo(ply.Comment).Because(ply.Label);
        }

        var last = reference.Plies[^1];
        await Assert.That(Fen.Format(record.FinalPosition)).IsEqualTo(last.AfterFen).Because(last.Label);
    }
}
