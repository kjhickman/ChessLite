using System.Text.Json;
using ChessLite.Parsing;

namespace ChessLite.Tests;

public sealed record NotationCase(
    string Id,
    string Pgn,
    string InitialFen,
    IReadOnlyDictionary<string, string> Headers,
    IReadOnlyList<NotationPly> Plies)
{
    private const string FileName = "notation-reference.jsonl";

    internal int Line { get; private init; }

    internal string Label => $"{FileName}:{Line} {Id} game";

    internal PgnResult Result => Headers["Result"] switch
    {
        "1-0" => PgnResult.WhiteWins,
        "0-1" => PgnResult.BlackWins,
        "1/2-1/2" => PgnResult.Draw,
        _ => PgnResult.Unknown,
    };

    public static IEnumerable<Func<NotationCase>> All() =>
        File.ReadLines(Path.Combine(AppContext.BaseDirectory, FileName))
            .Select((text, index) => Read(text, line: index + 1))
            .Select(reference => (Func<NotationCase>)(() => reference));

    public override string ToString() => Id;

    private static NotationCase Read(string text, int line)
    {
        var reference = JsonSerializer.Deserialize<NotationCase>(text, JsonSerializerOptions.Web)!;
        return reference with
        {
            Line = line,
            Plies = [.. reference.Plies.Select((ply, index) =>
                ply with { Label = $"{FileName}:{line} {reference.Id} ply {index + 1} {ply.San}" })],
        };
    }
}

public sealed record NotationPly(string San, string Uci, string Uci960, bool Castle, string AfterFen, string? Comment)
{
    internal string Label { get; init; } = San;

    internal MoveKey Key => new(
        Enum.Parse<Square>(Uci[..2]),
        Enum.Parse<Square>(Uci[2..4]),
        Promotion,
        Castle ? Enum.Parse<Square>(Uci960[2..4]) : Square.None);

    internal bool CanReadStandardUci => !Castle || Math.Abs(Key.From.GetFile() - Key.To.GetFile()) >= 2;

    private PromotedPieceType Promotion => Uci.Length == 4 ? PromotedPieceType.None : Uci[4] switch
    {
        'n' => PromotedPieceType.Knight,
        'b' => PromotedPieceType.Bishop,
        'r' => PromotedPieceType.Rook,
        'q' => PromotedPieceType.Queen,
        _ => throw new InvalidDataException($"{Label}: unknown promotion in '{Uci}'."),
    };
}

internal readonly record struct MoveKey(Square From, Square To, PromotedPieceType Promotion, Square CastleRook)
{
    internal static MoveKey FromMove(Move move)
    {
        var castle = move.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle;
        return new MoveKey(move.From, move.To, move.PromotedPieceType,
            castle ? move.GetCastlingRookSquares().From : Square.None);
    }
}
