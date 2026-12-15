using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class PositionEqualityTests
{
    private const string Chess960InnerRooks = "1r2k1r1/pppppppp/8/8/8/8/PPPPPPPP/1R2K1R1 w GBgb - 0 1";

    public static IEnumerable<string> Positions() =>
    [
        "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
        "r1bqkb1r/pppp1ppp/2n2n2/4p3/2B1P3/5N2/PPPP1PPP/RNBQK2R w KQkq - 4 4",
        Chess960InnerRooks,
        "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1",
    ];

    [Test]
    [MethodDataSource(nameof(Positions))]
    public async Task Equals_Clone_ReturnsTrue(string fen)
    {
        var position = Fen.Parse(fen);

        await Assert.That(position.Equals(position.Clone())).IsTrue();
    }

    [Test]
    [MethodDataSource(nameof(Positions))]
    public async Task Equals_ParseOfItsOwnFen_ReturnsTrue(string fen)
    {
        var position = Fen.Parse(fen);

        await Assert.That(Fen.Parse(Fen.Format(position)).Equals(position)).IsTrue();
    }

    [Test]
    [Arguments("WhitePawnPlacement", "4k3/8/8/8/8/8/4P3/4K3 w - - 0 1", "4k3/8/8/8/8/4P3/8/4K3 w - - 0 1")]
    [Arguments("BlackKingPlacement", "4k3/8/8/8/8/8/8/4K3 w - - 0 1", "3k4/8/8/8/8/8/8/4K3 w - - 0 1")]
    [Arguments("SideToMove", "4k3/8/8/8/8/8/8/4K3 w - - 0 1", "4k3/8/8/8/8/8/8/4K3 b - - 0 1")]
    [Arguments("CastlingRights",
        "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1", "r3k2r/8/8/8/8/8/8/R3K2R w Kkq - 0 1")]
    [Arguments("CapturableEnPassantTarget",
        "rnbqkbnr/ppp1pppp/8/8/3pP3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 2",
        "rnbqkbnr/ppp1pppp/8/8/3pP3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 2")]
    [Arguments("UncapturableEnPassantTarget",
        "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1",
        "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1")]
    [Arguments("HalfmoveClock", "4k3/8/8/8/8/8/8/4K3 w - - 0 1", "4k3/8/8/8/8/8/8/4K3 w - - 5 1")]
    [Arguments("FullmoveNumber", "4k3/8/8/8/8/8/8/4K3 w - - 0 1", "4k3/8/8/8/8/8/8/4K3 w - - 0 7")]
    [Arguments("Chess960CastlingRook", "4k3/8/8/8/8/8/8/4K1RR w G - 0 1", "4k3/8/8/8/8/8/8/4K1RR w K - 0 1")]
    public async Task Equals_PositionsDifferingInOneFenField_ReturnsFalse(string _, string fen, string otherFen)
    {
        var position = Fen.Parse(fen);
        var other = Fen.Parse(otherFen);

        await Assert.That(Fen.Format(position)).IsNotEqualTo(Fen.Format(other));
        await Assert.That(position.Equals(other)).IsFalse();
        await Assert.That(other.Equals(position)).IsFalse();
    }

    [Test]
    public async Task Equals_SamePositionByTwoMoveOrders_ReturnsTrue()
    {
        var game = new Game();
        var transposed = new Game();
        foreach (var (move, transposedMove) in new[] { ("g1f3", "b1c3"), ("g8f6", "g8f6"), ("b1c3", "g1f3") })
        {
            game.MakeUciMove(move);
            transposed.MakeUciMove(transposedMove);
        }

        await Assert.That(game.Position.Equals(transposed.Position)).IsTrue();
        await Assert.That(game.Position.GetHashCode()).IsEqualTo(transposed.Position.GetHashCode());
    }

    [Test]
    [Arguments("AllRightsLost", "e1f1 e8f8", "None None None None")]
    [Arguments("SomeRightsLost", "g1h1 b8a8", "None b1 g8 None")]
    public async Task Equals_Chess960GameAfterLosingCastlingRights_EqualsParseOfItsFen(
        string _,
        string moves,
        string expectedRooks)
    {
        var game = new Game(Fen.Parse(Chess960InnerRooks));
        var startingRooks = Chess960.CastlingRooks(game.Position);
        foreach (var move in moves.Split(' '))
        {
            game.MakeUciMove(move, chess960: true);
        }

        await Assert.That(startingRooks).IsEqualTo("g1 b1 g8 b8");
        await Assert.That(Chess960.CastlingRooks(game.Position)).IsEqualTo(expectedRooks);
        await Assert.That(game.Position.Equals(Fen.Parse(Fen.Format(game.Position)))).IsTrue();
    }

    [Test]
    [Arguments("CaptureLegal", "rnbqkbnr/ppp1pppp/8/8/3p4/8/PPPPPPPP/RNBQKBNR w KQkq - 0 3", true)]
    [Arguments("CapturingPawnPinned", "8/6k1/8/8/3p4/8/1B2P3/4K3 w - - 0 1", false)]
    public async Task Equals_AfterDoublePawnPush_EqualsParseOfItsFen(string _, string fen, bool hasLegalEnPassant)
    {
        var game = new Game(Fen.Parse(fen));
        game.MakeUciMove("e2e4");

        await Assert.That(game.Position.EnPassantTarget).IsEqualTo(Square.e3);
        await Assert.That(game.Position.HasLegalEnPassant).IsEqualTo(hasLegalEnPassant);
        await Assert.That(game.Position.Equals(Fen.Parse(Fen.Format(game.Position)))).IsTrue();
    }

    [Test]
    public async Task Equals_EqualDistinctPositions_DoesNotAllocate()
    {
        var position = Fen.Parse(Chess960InnerRooks);
        var other = Fen.Parse(Chess960InnerRooks);
        var equal = false;

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1_000, () => equal = position.Equals(other));

        await Assert.That(equal).IsTrue();
        await Assert.That(allocated).IsEqualTo(0);
    }

    [Test]
    public async Task HashSetContains_EqualDistinctPosition_ReturnsTrue()
    {
        var position = new Position();
        var other = new Position();
        var positions = new HashSet<Position> { position };

        await Assert.That(positions.Contains(other)).IsTrue();
        await Assert.That(other.GetHashCode()).IsEqualTo(position.GetHashCode());
    }

    [Test]
    public async Task EqualityOperators_EqualUnequalAndNullOperands_AgreeWithEquals()
    {
        var position = new Position();
        var equal = new Position();
        var unequal = Fen.Parse("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR b KQkq - 0 1");
        Position? none = null;

        await Assert.That((position == equal, position != equal, position.Equals((object)equal))).IsEqualTo((true, false, true));
        await Assert.That((position == unequal, position != unequal, position.Equals((object)unequal))).IsEqualTo((false, true, false));
        await Assert.That((none == null, position == none, none == position)).IsEqualTo((true, false, false));
        await Assert.That((position != none, none != position, position.Equals((object?)none))).IsEqualTo((true, true, false));
    }

    [Test]
    [Arguments("Kiwipete", "r3k2r/p1ppqpb1/bn2pnp1/3P4/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1")]
    [Arguments("EnPassant", "8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1")]
    [Arguments("Chess960InnerRooks", Chess960InnerRooks)]
    public async Task Equals_EveryPositionToDepthThree_AgreesWithFenText(string _, string fen)
    {
        var game = new Game(Fen.Parse(fen));
        var byPlacement = new Dictionary<string, List<(string Fen, Position Position)>>();
        var mismatches = new List<string>();

        LegalMoveTree.VisitPositions(game, depth: 3, _ =>
        {
            var written = Fen.Format(game.Position);
            var reparsed = Fen.Parse(written);
            if (!(game.Position == reparsed)
                || !game.Position.Equals(reparsed)
                || game.Position.GetHashCode() != reparsed.GetHashCode())
            {
                mismatches.Add(written);
            }

            var placement = written[..written.IndexOf(' ')];
            if (!byPlacement.TryGetValue(placement, out var group))
            {
                group = [];
                byPlacement[placement] = group;
            }

            group.Add((written, game.Position.Clone()));
        });

        foreach (var group in byPlacement.Values)
        {
            for (var i = 0; i < group.Count; i++)
            {
                for (var j = i + 1; j < group.Count; j++)
                {
                    var a = group[i];
                    var b = group[j];
                    var sameFen = a.Fen == b.Fen;
                    if ((a.Position == b.Position) != sameFen
                        || a.Position.Equals(b.Position) != sameFen
                        || (sameFen && a.Position.GetHashCode() != b.Position.GetHashCode()))
                    {
                        mismatches.Add($"{a.Fen} vs {b.Fen}");
                    }
                }
            }
        }

        await Assert.That(mismatches).IsEmpty();
    }
}
