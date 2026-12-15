using BenchmarkDotNet.Attributes;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Benchmarks;

[MemoryDiagnoser]
public class PolyglotKeyBenchmarks
{
    public static IEnumerable<PolyglotKeyScenario> PolyglotKeyScenarios =>
    [
        new PolyglotKeyScenario(
            "StartingPosition",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            HasCastlingRights: true,
            HasCapturableEnPassant: false,
            SpecKey: 0x463B96181691FC9C),
        new PolyglotKeyScenario(
            "CastlingMiddlegame",
            "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1",
            HasCastlingRights: true,
            HasCapturableEnPassant: false),
        new PolyglotKeyScenario(
            "EnPassant",
            "rnbqkbnr/ppp1p1pp/8/3pPp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3",
            HasCastlingRights: true,
            HasCapturableEnPassant: true,
            SpecKey: 0x22A48B5A8E47FF78),
        new PolyglotKeyScenario(
            "Endgame",
            "8/8/1k6/6N1/1pp3P1/1P3K1p/8/8 w - - 0 9",
            HasCastlingRights: false,
            HasCapturableEnPassant: false),
    ];

    [ParamsSource(nameof(PolyglotKeyScenarios))]
    public PolyglotKeyScenario Scenario { get; set; } = null!;

    private Position _position = null!;

    [GlobalSetup]
    public void Setup()
    {
        _position = Fen.Parse(Scenario.Fen);
        if ((_position.CastlingRights != CastlingRights.None) != Scenario.HasCastlingRights
            || (_position.LegalEnPassantTarget != Square.None) != Scenario.HasCapturableEnPassant)
        {
            throw new InvalidOperationException($"{Scenario.Label} does not have the castling rights or en passant square its label claims.");
        }

        if (Scenario.SpecKey is { } specKey && Polyglot.Key(_position) != specKey)
        {
            throw new InvalidOperationException($"{Scenario.Label} key is {Polyglot.Key(_position):X16}, expected {specKey:X16}.");
        }
    }

    [Benchmark]
    public ulong Key()
    {
        return Polyglot.Key(_position);
    }

    public sealed record PolyglotKeyScenario(
        string Label,
        string Fen,
        bool HasCastlingRights,
        bool HasCapturableEnPassant,
        ulong? SpecKey = null) : Scenario(Label);
}
