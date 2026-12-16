using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;
using ChessLite.State;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class FenParsingBenchmarks
{
    public static IEnumerable<FenParseScenario> FenScenarios =>
    [
        new FenParseScenario(
            "StartingPosition",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"),
        new FenParseScenario(
            "ComplexMiddlegame",
            "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1"),
        new FenParseScenario(
            "SimpleEndgame",
            "8/8/1k6/6N1/1pp3P1/1P3K1p/8/8 w - - 0 9"),
        new FenParseScenario(
            "WithEnPassant",
            "rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3"),
        new FenParseScenario(
            "MalformedRank",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPP/RNBQKBNR w KQkq - 0 1",
            WellFormed: false),
        new FenParseScenario(
            "MissingKing",
            "rnbq1bnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQ - 0 1",
            Errors: PositionValidationError.MissingBlackKing),
    ];

    private readonly Game _game = new();

    [ParamsSource(nameof(FenScenarios))]
    public FenParseScenario Scenario { get; set; } = null!;

    [GlobalSetup]
    public void Setup()
    {
        var wellFormed = Fen.TryParseBuilder(Scenario.Fen, out var builder);
        if (wellFormed != Scenario.WellFormed)
        {
            throw new InvalidOperationException(
                $"{Scenario.Label}: expected the FEN syntax to be {(Scenario.WellFormed ? "valid" : "invalid")}.");
        }

        if (builder is not null)
        {
            builder.TryBuild(out _, out var errors);
            if (errors != Scenario.Errors)
            {
                throw new InvalidOperationException(
                    $"{Scenario.Label}: expected validation errors {Scenario.Errors}, got {errors}.");
            }
        }
    }

    [Benchmark]
    public Position? ParseFen()
    {
        Fen.TryParse(Scenario.Fen, out var position);
        return position;
    }

    [Benchmark]
    public bool ResetGame() => _game.TryResetPosition(Scenario.Fen);

    public sealed record FenParseScenario(
        string Label,
        string Fen,
        bool WellFormed = true,
        PositionValidationError Errors = PositionValidationError.None) : Scenario(Label);
}
