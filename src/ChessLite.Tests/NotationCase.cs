using System.Collections.ObjectModel;
using System.Text.Json;
using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;

namespace ChessLite.Tests;

public sealed record NotationCase
{
    private const string FileName = "notation-reference.jsonl";
    private static readonly string[] Roster = ["Event", "Site", "Date", "Round", "White", "Black", "Result"];

    private NotationCase(string id, int line, string pgn, string initialFen,
        IReadOnlyDictionary<string, string> headers, PgnResult result, IReadOnlyList<NotationPly> plies)
    {
        Id = id;
        Line = line;
        Pgn = pgn;
        InitialFen = initialFen;
        Headers = headers;
        Result = result;
        Plies = plies;
    }

    internal string Id { get; }

    internal int Line { get; }

    internal string Pgn { get; }

    internal string InitialFen { get; }

    internal IReadOnlyDictionary<string, string> Headers { get; }

    internal PgnResult Result { get; }

    internal IReadOnlyList<NotationPly> Plies { get; }

    internal string Label => $"{FileName}:{Line} {Id} game";

    public static IEnumerable<Func<NotationCase>> All() =>
        Load().Select(reference => (Func<NotationCase>)(() => reference));

    public override string ToString() => Id;

    private static IReadOnlyList<NotationCase> Load()
    {
        var games = new List<NotationCase>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var text in File.ReadLines(Path.Combine(AppContext.BaseDirectory, FileName)))
        {
            var line = games.Count + 1;
            try
            {
                using var document = JsonDocument.Parse(text);
                var game = ReadGame(document.RootElement, line);
                if (!ids.Add(game.Id))
                {
                    throw new FormatException($"Duplicate game ID '{game.Id}'.");
                }

                games.Add(game);
            }
            catch (Exception error) when (error is JsonException or FormatException)
            {
                throw new InvalidDataException($"{FileName}:{line}: {error.Message}", error);
            }
        }

        if (games.Count == 0)
        {
            throw new InvalidDataException($"{FileName}:1: Expected at least one game.");
        }

        return games;
    }

    private static NotationCase ReadGame(JsonElement row, int line)
    {
        var fields = ReadObject(row, "game");
        var id = ReadText(Require(fields, "id"), "id");
        var pgn = ReadText(Require(fields, "pgn"), "pgn");
        var initialFen = ReadFen(Require(fields, "initialFen"), "initialFen");
        var headers = ReadObject(Require(fields, "headers"), "headers")
            .ToDictionary(pair => pair.Key, pair => ReadText(pair.Value, $"headers.{pair.Key}"), StringComparer.Ordinal);
        foreach (var tag in Roster)
        {
            if (!headers.ContainsKey(tag))
            {
                throw new FormatException($"Missing headers.{tag}.");
            }
        }

        var result = ReadResult(headers["Result"]);
        var hasFen = headers.TryGetValue("FEN", out var fenTag);
        var hasSetup = headers.TryGetValue("SetUp", out var setupTag);
        if (hasSetup != hasFen || (hasFen && (setupTag != "1" || fenTag != initialFen)))
        {
            throw new FormatException("Expected matching headers.SetUp, headers.FEN and initialFen.");
        }

        if (headers.TryGetValue("Variant", out var variant) && (variant != "Chess960" || !hasFen))
        {
            throw new FormatException("Expected headers.Variant 'Chess960' with a FEN tag.");
        }

        var wirePlies = Require(fields, "plies");
        if (fields.Count != 5 || wirePlies.ValueKind != JsonValueKind.Array || wirePlies.GetArrayLength() == 0)
        {
            throw new FormatException("Expected five game fields and a nonempty plies array.");
        }

        var plies = new NotationPly[wirePlies.GetArrayLength()];
        foreach (var (index, ply) in wirePlies.EnumerateArray().Index())
        {
            var label = $"{FileName}:{line} {id} ply {index + 1}";
            try
            {
                plies[index] = ReadPly(ply, label);
            }
            catch (FormatException error)
            {
                throw new FormatException($"{id} ply {index + 1}: {error.Message}", error);
            }
        }

        return new NotationCase(id, line, pgn, initialFen, new ReadOnlyDictionary<string, string>(headers),
            result, Array.AsReadOnly(plies));
    }

    private static NotationPly ReadPly(JsonElement ply, string label)
    {
        var fields = ReadObject(ply, "ply");
        var san = ReadText(Require(fields, "san"), "san");
        var uci = ReadText(Require(fields, "uci"), "uci");
        var uci960 = ReadText(Require(fields, "uci960"), "uci960");
        var afterFen = ReadFen(Require(fields, "afterFen"), "afterFen");
        var commentValue = Require(fields, "comment");
        var comment = commentValue.ValueKind == JsonValueKind.Null ? null : ReadText(commentValue, "comment");
        var castle = Require(fields, "castle").ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw new FormatException("Expected a boolean castle field."),
        };

        if (fields.Count != 6 || san.Any(char.IsWhiteSpace))
        {
            throw new FormatException("Expected six ply fields and a SAN token without whitespace.");
        }

        var (from, to, promotion) = ReadUci(uci, "uci");
        var (rookFrom, rookTo, rookPromotion) = ReadUci(uci960, "uci960");
        var castleSan = san.TrimEnd('+', '#');
        if (from != rookFrom || promotion != rookPromotion || castle != (castleSan is "O-O" or "O-O-O"))
        {
            throw new FormatException("SAN, UCI and castle discriminator disagree.");
        }

        if (castle)
        {
            var kingside = castleSan == "O-O";
            var rank = from.GetRank();
            if (promotion != PromotedPieceType.None || rank is not (0 or 7) || to.GetRank() != rank ||
                rookTo.GetRank() != rank || rookTo == from || to.GetFile() != (kingside ? 6 : 2) ||
                (rookTo.GetFile() > from.GetFile()) != kingside)
            {
                throw new FormatException("Invalid castling coordinates.");
            }
        }
        else if (to != rookTo || from == to)
        {
            throw new FormatException("Invalid non-castling coordinates.");
        }

        var key = new MoveKey(from, to, promotion, castle ? rookTo : Square.None);
        return new NotationPly($"{label} {san}", san, uci, uci960, afterFen, comment, key);
    }

    private static Dictionary<string, JsonElement> ReadObject(JsonElement value, string field)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException($"Expected an object for {field}.");
        }

        var fields = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var property in value.EnumerateObject())
        {
            if (string.IsNullOrWhiteSpace(property.Name) || !fields.TryAdd(property.Name, property.Value))
            {
                throw new FormatException($"Invalid or duplicate property '{property.Name}' in {field}.");
            }
        }

        return fields;
    }

    private static JsonElement Require(Dictionary<string, JsonElement> fields, string name) =>
        fields.TryGetValue(name, out var value) ? value : throw new FormatException($"Missing {name}.");

    private static string ReadText(JsonElement value, string field) =>
        value.ValueKind == JsonValueKind.String && value.GetString() is { } text && !string.IsNullOrWhiteSpace(text)
            ? text : throw new FormatException($"Expected a nonempty string for {field}.");

    private static string ReadFen(JsonElement value, string field)
    {
        var text = ReadText(value, field);
        var parts = text.Split(' ');
        if (parts.Length != 6 || parts.Any(part => part.Length == 0 || part.Any(char.IsWhiteSpace)))
        {
            throw new FormatException($"Expected six FEN fields in {field}.");
        }

        return text;
    }

    private static (Square From, Square To, PromotedPieceType Promotion) ReadUci(string uci, string field)
    {
        if (uci.Length is not (4 or 5) || uci[0] is < 'a' or > 'h' || uci[1] is < '1' or > '8' ||
            uci[2] is < 'a' or > 'h' || uci[3] is < '1' or > '8')
        {
            throw new FormatException($"Invalid {field} coordinates '{uci}'.");
        }

        var promotion = uci.Length == 4 ? PromotedPieceType.None : uci[4] switch
        {
            'n' => PromotedPieceType.Knight,
            'b' => PromotedPieceType.Bishop,
            'r' => PromotedPieceType.Rook,
            'q' => PromotedPieceType.Queen,
            _ => throw new FormatException($"Invalid {field} promotion '{uci}'."),
        };
        return (SquareExtensions.FromRankFile(uci[1] - '1', uci[0] - 'a'),
            SquareExtensions.FromRankFile(uci[3] - '1', uci[2] - 'a'), promotion);
    }

    private static PgnResult ReadResult(string token) => token switch
    {
        "*" => PgnResult.Unknown,
        "1-0" => PgnResult.WhiteWins,
        "0-1" => PgnResult.BlackWins,
        "1/2-1/2" => PgnResult.Draw,
        _ => throw new FormatException($"Unknown fixture result token '{token}'."),
    };
}

internal sealed record NotationPly(string Label, string San, string Uci, string Uci960,
    string AfterFen, string? Comment, MoveKey Key)
{
    internal bool CanReadStandardUci =>
        Key.CastleRook == Square.None || Math.Abs(Key.From.GetFile() - Key.To.GetFile()) >= 2;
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
