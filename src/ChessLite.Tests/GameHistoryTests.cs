using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public class GameHistoryTests
{
    private const string RepetitionFen = "4k1n1/8/8/8/8/8/8/1N2K3 w - - 0 1";

    private static readonly Move[] RepetitionCycle =
    [
        Move.CreateQuiet(Square.b1, Square.d2, PieceType.WhiteKnight),
        Move.CreateQuiet(Square.g8, Square.f6, PieceType.BlackKnight),
        Move.CreateQuiet(Square.d2, Square.b1, PieceType.WhiteKnight),
        Move.CreateQuiet(Square.f6, Square.g8, PieceType.BlackKnight),
    ];

    [Test]
    public async Task ResetPosition_AfterMoves_ClearsAllHistory()
    {
        var game = new Game(Fen.Parse(RepetitionFen));
        MakeMoves(game, 8);
        await Assert.That(game.GetCurrentDrawClaims()).IsEqualTo(DrawClaim.ThreefoldRepetition);

        game.ResetPosition(Fen.Parse(RepetitionFen));

        await Assert.That(game.GetMoveHistory().Count()).IsEqualTo(0);
        await Assert.That(game.GetCurrentDrawClaims()).IsEqualTo(DrawClaim.None);

        var exception = Assert.Throws<InvalidOperationException>(game.UndoMove);
        await Assert.That(exception).IsNotNull();
        await Assert.That(Fen.Format(game)).IsEqualTo(RepetitionFen);

        game.MakeMoveUnchecked(RepetitionCycle[0]);
        game.UndoMove();
        await Assert.That(Fen.Format(game)).IsEqualTo(RepetitionFen);
    }

    [Test]
    public async Task MakeMove_WhenHistoryExceedsInitialCapacity_CanUndoAllMoves()
    {
        const int plyCount = 516;
        var game = new Game(Fen.Parse(RepetitionFen));

        MakeMoves(game, plyCount);

        await Assert.That(game.GetMoveHistory().Count()).IsEqualTo(plyCount);

        for (var i = 0; i < plyCount; i++)
        {
            game.UndoMove();
        }

        await Assert.That(game.GetMoveHistory().Count()).IsEqualTo(0);
        await Assert.That(Fen.Format(game)).IsEqualTo(RepetitionFen);
    }

    [Test]
    public async Task MakeNullMove_WhenHistoryExceedsInitialCapacity_CanUndoAllMoves()
    {
        const int plyCount = 516;
        var game = new Game(Fen.Parse(RepetitionFen));

        for (var i = 0; i < plyCount; i++)
        {
            game.MakeNullMove();
        }

        await Assert.That(game.GetMoveHistory().Count()).IsEqualTo(plyCount);

        for (var i = 0; i < plyCount; i++)
        {
            game.UndoMove();
        }

        await Assert.That(game.GetMoveHistory().Count()).IsEqualTo(0);
        await Assert.That(Fen.Format(game)).IsEqualTo(RepetitionFen);
    }

    [Test]
    public async Task MakeAndUndo_WithReservedHistoryCapacity_DoesNotAllocate()
    {
        const int plyCount = 600;
        var game = new Game(Fen.Parse(RepetitionFen), plyCount);

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1, () =>
        {
            MakeMoves(game, plyCount);
            for (var i = 0; i < plyCount; i++)
            {
                game.UndoMove();
            }
        });

        await Assert.That(allocated).IsEqualTo(0);
    }

    [Test]
    public async Task MakeNullMoveAndUndo_WithReservedHistoryCapacity_DoesNotAllocate()
    {
        const int plyCount = 600;
        var game = new Game(Fen.Parse(RepetitionFen), plyCount);

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1, () =>
        {
            for (var i = 0; i < plyCount; i++)
            {
                game.MakeNullMoveUnchecked();
            }
            for (var i = 0; i < plyCount; i++)
            {
                game.UndoMove();
            }
        });

        await Assert.That(allocated).IsEqualTo(0);
    }

    [Test]
    public async Task MakeMoveAndUndo_FirstUseOfReservedHistoryCapacity_DoesNotAllocate()
    {
        const int plyCount = 64;
        Move[] knightShuffle =
        [
            Move.CreateQuiet(Square.g1, Square.f3, PieceType.WhiteKnight),
            Move.CreateQuiet(Square.g8, Square.f6, PieceType.BlackKnight),
            Move.CreateQuiet(Square.f3, Square.g1, PieceType.WhiteKnight),
            Move.CreateQuiet(Square.f6, Square.g8, PieceType.BlackKnight),
        ];
        var freshGames = new Game[Allocations.RunCount];
        for (var i = 0; i < freshGames.Length; i++)
        {
            freshGames[i] = new Game(plyCount);
        }
        var nextGame = 0;

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1, () =>
        {
            var game = freshGames[nextGame++];
            for (var i = 0; i < plyCount / 2; i++)
            {
                game.MakeMoveUnchecked(knightShuffle[i % knightShuffle.Length]);
            }
            for (var i = 0; i < plyCount / 2; i++)
            {
                game.MakeNullMoveUnchecked();
            }
            for (var i = 0; i < plyCount; i++)
            {
                game.UndoMove();
            }
        });

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(nextGame).IsEqualTo(freshGames.Length);
        await Assert.That(Fen.Format(freshGames[^1])).IsEqualTo(Fen.Format(new Game()));
    }

    [Test]
    public async Task Game_WhenHistoryCapacityIsInvalid_ThrowsArgumentOutOfRangeException()
    {
        var negativeException = Assert.Throws<ArgumentOutOfRangeException>(() => new Game(-1));
        var tooLargeException = Assert.Throws<ArgumentOutOfRangeException>(() => new Game(Array.MaxLength));

        await Assert.That(negativeException).IsNotNull();
        await Assert.That(tooLargeException).IsNotNull();
    }

    [Test]
    public async Task Game_WhenHistoryCapacityIsZero_GrowsOnFirstMove()
    {
        var game = new Game(0);
        var initialFen = Fen.Format(game);

        game.MakeMoveUnchecked(Move.CreateQuiet(Square.g1, Square.f3, PieceType.WhiteKnight));
        game.UndoMove();

        await Assert.That(Fen.Format(game)).IsEqualTo(initialFen);
    }

    private static void MakeMoves(Game game, int plyCount)
    {
        for (var i = 0; i < plyCount; i++)
        {
            game.MakeMoveUnchecked(RepetitionCycle[i % RepetitionCycle.Length]);
        }
    }
}
