using ChessLite.Movement;
using ChessLite.Parsing;

namespace ChessLite.Tests;

internal static class LegalMoveTree
{
    internal static int VisitPositions(Game game, int depth, Action<ReadOnlySpan<Move>> visit)
    {
        Span<Move> buffer = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var legalMoves = buffer[..game.WriteLegalMoves(buffer)];
        visit(legalMoves);
        if (depth == 0)
        {
            return 1;
        }

        var positions = 1;
        foreach (var move in legalMoves)
        {
            game.MakeMoveUnchecked(move);
            positions += VisitPositions(game, depth - 1, visit);
            game.UndoMove();
        }

        return positions;
    }

    internal static void CompareGeneratedMoves(
        Game game,
        ReadOnlySpan<Move> legalMoves,
        Func<Move, bool> belongs,
        Func<Span<Move>, int> generate,
        string generator,
        List<string> mismatches)
    {
        Span<Move> buffer = stackalloc Move[MoveGeneration.MaxLegalMoves];
        var generated = buffer[..generate(buffer)];
        var expectedCount = 0;
        var allGenerated = true;
        foreach (var move in legalMoves)
        {
            if (belongs(move))
            {
                expectedCount++;
                allGenerated &= generated.Contains(move);
            }
        }

        if (!allGenerated || expectedCount != generated.Length)
        {
            var expected = Describe(legalMoves.ToArray().Where(belongs));
            var actual = Describe(generated.ToArray());
            mismatches.Add($"{Fen.Format(game.Position)} {generator}: expected [{expected}] got [{actual}]");
        }
    }

    private static string Describe(IEnumerable<Move> moves) => string.Join(' ', moves.Select(move => move.ToString()).Order());
}
