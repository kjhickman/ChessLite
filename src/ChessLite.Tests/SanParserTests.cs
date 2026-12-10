using ChessLite.Movement;
using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

public class SanParserTests
{
    private static readonly string[] PerftFens =
    [
        "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
        "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1",
        "4k3/8/8/8/8/8/8/4K2R w K - 0 1",
        "4k3/8/8/8/8/8/8/R3K3 w Q - 0 1",
        "4k2r/8/8/8/8/8/8/4K3 w k - 0 1",
        "r3k3/8/8/8/8/8/8/4K3 w q - 0 1",
        "4k3/8/8/8/8/8/8/R3K2R w KQ - 0 1",
        "r3k2r/8/8/8/8/8/8/4K3 w kq - 0 1",
        "8/8/8/8/8/8/6k1/4K2R w K - 0 1",
        "8/8/8/8/8/8/1k6/R3K3 w Q - 0 1",
        "4k2r/6K1/8/8/8/8/8/8 w k - 0 1",
        "r3k3/1K6/8/8/8/8/8/8 w q - 0 1",
        "r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1",
        "r3k2r/8/8/8/8/8/8/1R2K2R w Kkq - 0 1",
        "r3k2r/8/8/8/8/8/8/2R1K2R w Kkq - 0 1",
        "r3k2r/8/8/8/8/8/8/R3K1R1 w Qkq - 0 1",
        "1r2k2r/8/8/8/8/8/8/R3K2R w KQk - 0 1",
        "2r1k2r/8/8/8/8/8/8/R3K2R w KQk - 0 1",
        "r3k1r1/8/8/8/8/8/8/R3K2R w KQq - 0 1",
        "4k3/8/8/8/8/8/8/4K2R b K - 0 1",
        "4k3/8/8/8/8/8/8/R3K3 b Q - 0 1",
        "4k2r/8/8/8/8/8/8/4K3 b k - 0 1",
        "r3k3/8/8/8/8/8/8/4K3 b q - 0 1",
        "4k3/8/8/8/8/8/8/R3K2R b KQ - 0 1",
        "r3k2r/8/8/8/8/8/8/4K3 b kq - 0 1",
        "8/8/8/8/8/8/6k1/4K2R b K - 0 1",
        "8/8/8/8/8/8/1k6/R3K3 b Q - 0 1",
        "4k2r/6K1/8/8/8/8/8/8 b k - 0 1",
        "r3k3/1K6/8/8/8/8/8/8 b q - 0 1",
        "r3k2r/8/8/8/8/8/8/R3K2R b KQkq - 0 1",
        "r3k2r/8/8/8/8/8/8/1R2K2R b Kkq - 0 1",
        "r3k2r/8/8/8/8/8/8/2R1K2R b Kkq - 0 1",
        "r3k2r/8/8/8/8/8/8/R3K1R1 b Qkq - 0 1",
        "1r2k2r/8/8/8/8/8/8/R3K2R b KQk - 0 1",
        "2r1k2r/8/8/8/8/8/8/R3K2R b KQk - 0 1",
        "r3k1r1/8/8/8/8/8/8/R3K2R b KQq - 0 1",
        "8/1n4N1/2k5/8/8/5K2/1N4n1/8 w - - 0 1",
        "8/1k6/8/5N2/8/4n3/8/2K5 w - - 0 1",
        "8/8/4k3/3Nn3/3nN3/4K3/8/8 w - - 0 1",
        "K7/8/2n5/1n6/8/8/8/k6N w - - 0 1",
        "k7/8/2N5/1N6/8/8/8/K6n w - - 0 1",
        "8/1n4N1/2k5/8/8/5K2/1N4n1/8 b - - 0 1",
        "8/1k6/8/5N2/8/4n3/8/2K5 b - - 0 1",
        "8/8/3K4/3Nn3/3nN3/4k3/8/8 b - - 0 1",
        "K7/8/2n5/1n6/8/8/8/k6N b - - 0 1",
        "k7/8/2N5/1N6/8/8/8/K6n b - - 0 1",
        "B6b/8/8/8/2K5/4k3/8/b6B w - - 0 1",
        "8/8/1B6/7b/7k/8/2B1b3/7K w - - 0 1",
        "k7/B7/1B6/1B6/8/8/8/K6b w - - 0 1",
        "K7/b7/1b6/1b6/8/8/8/k6B w - - 0 1",
        "B6b/8/8/8/2K5/5k2/8/b6B b - - 0 1",
        "8/8/1B6/7b/7k/8/2B1b3/7K b - - 0 1",
        "k7/B7/1B6/1B6/8/8/8/K6b b - - 0 1",
        "K7/b7/1b6/1b6/8/8/8/k6B b - - 0 1",
        "7k/RR6/8/8/8/8/rr6/7K w - - 0 1",
        "R6r/8/8/2K5/5k2/8/8/r6R w - - 0 1",
        "7k/RR6/8/8/8/8/rr6/7K b - - 0 1",
        "R6r/8/8/2K5/5k2/8/8/r6R b - - 0 1",
        "6kq/8/8/8/8/8/8/7K w - - 0 1",
        "6KQ/8/8/8/8/8/8/7k b - - 0 1",
        "K7/8/8/3Q4/4q3/8/8/7k w - - 0 1",
        "6qk/8/8/8/8/8/8/7K b - - 0 1",
        "K7/8/8/3Q4/4q3/8/8/7k b - - 0 1",
        "8/8/8/8/8/K7/P7/k7 w - - 0 1",
        "8/8/8/8/8/7K/7P/7k w - - 0 1",
        "K7/p7/k7/8/8/8/8/8 w - - 0 1",
        "7K/7p/7k/8/8/8/8/8 w - - 0 1",
        "8/2k1p3/3pP3/3P2K1/8/8/8/8 w - - 0 1",
        "8/8/8/8/8/7K/7P/7k b - - 0 1",
        "K7/p7/k7/8/8/8/8/8 b - - 0 1",
        "7K/7p/7k/8/8/8/8/8 b - - 0 1",
        "8/2k1p3/3pP3/3P2K1/8/8/8/8 b - - 0 1",
        "8/8/8/8/8/4k3/4P3/4K3 w - - 0 1",
        "4k3/4p3/4K3/8/8/8/8/8 b - - 0 1",
        "8/8/7k/7p/7P/7K/8/8 w - - 0 1",
        "8/8/k7/p7/P7/K7/8/8 w - - 0 1",
        "8/8/3k4/3p4/3P4/3K4/8/8 w - - 0 1",
        "8/3k4/3p4/8/3P4/3K4/8/8 w - - 0 1",
        "8/8/3k4/3p4/8/3P4/3K4/8 w - - 0 1",
        "k7/8/3p4/8/3P4/8/8/7K w - - 0 1",
        "8/8/7k/7p/7P/7K/8/8 b - - 0 1",
        "8/8/k7/p7/P7/K7/8/8 b - - 0 1",
        "8/8/3k4/3p4/3P4/3K4/8/8 b - - 0 1",
        "8/3k4/3p4/8/3P4/3K4/8/8 b - - 0 1",
        "8/8/3k4/3p4/8/3P4/3K4/8 b - - 0 1",
        "k7/8/3p4/8/3P4/8/8/7K b - - 0 1",
        "7k/3p4/8/8/3P4/8/8/K7 w - - 0 1",
        "7k/8/8/3p4/8/8/3P4/K7 w - - 0 1",
        "k7/8/8/7p/6P1/8/8/K7 w - - 0 1",
        "k7/8/7p/8/8/6P1/8/K7 w - - 0 1",
        "k7/8/8/6p1/7P/8/8/K7 w - - 0 1",
        "k7/8/6p1/8/8/7P/8/K7 w - - 0 1",
        "k7/8/8/3p4/4p3/8/8/7K w - - 0 1",
        "k7/8/3p4/8/8/4P3/8/7K w - - 0 1",
        "7k/3p4/8/8/3P4/8/8/K7 b - - 0 1",
        "7k/8/8/3p4/8/8/3P4/K7 b - - 0 1",
        "k7/8/8/7p/6P1/8/8/K7 b - - 0 1",
        "k7/8/7p/8/8/6P1/8/K7 b - - 0 1",
        "k7/8/8/6p1/7P/8/8/K7 b - - 0 1",
        "k7/8/6p1/8/8/7P/8/K7 b - - 0 1",
        "k7/8/8/3p4/4p3/8/8/7K b - - 0 1",
        "k7/8/3p4/8/8/4P3/8/7K b - - 0 1",
        "7k/8/8/p7/1P6/8/8/7K w - - 0 1",
        "7k/8/p7/8/8/1P6/8/7K w - - 0 1",
        "7k/8/8/1p6/P7/8/8/7K w - - 0 1",
        "7k/8/1p6/8/8/P7/8/7K w - - 0 1",
        "k7/7p/8/8/8/8/6P1/K7 w - - 0 1",
        "k7/6p1/8/8/8/8/7P/K7 w - - 0 1",
        "3k4/3pp3/8/8/8/8/3PP3/3K4 w - - 0 1",
        "7k/8/8/p7/1P6/8/8/7K b - - 0 1",
        "7k/8/p7/8/8/1P6/8/7K b - - 0 1",
        "7k/8/8/1p6/P7/8/8/7K b - - 0 1",
        "7k/8/1p6/8/8/P7/8/7K b - - 0 1",
        "k7/7p/8/8/8/8/6P1/K7 b - - 0 1",
        "k7/6p1/8/8/8/8/7P/K7 b - - 0 1",
        "3k4/3pp3/8/8/8/8/3PP3/3K4 b - - 0 1",
        "8/Pk6/8/8/8/8/6Kp/8 w - - 0 1",
        "n1n5/1Pk5/8/8/8/8/5Kp1/5N1N w - - 0 1",
        "8/PPPk4/8/8/8/8/4Kppp/8 w - - 0 1",
        "n1n5/PPPk4/8/8/8/8/4Kppp/5N1N w - - 0 1",
        "8/Pk6/8/8/8/8/6Kp/8 b - - 0 1",
        "n1n5/1Pk5/8/8/8/8/5Kp1/5N1N b - - 0 1",
        "8/PPPk4/8/8/8/8/4Kppp/8 b - - 0 1",
        "n1n5/PPPk4/8/8/8/8/4Kppp/5N1N b - - 0 1",
        "8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1",
        "rnbqkb1r/ppppp1pp/7n/4Pp2/8/8/PPPP1PPP/RNBQKBNR w KQkq f6 0 3",
        "rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8",
        "r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1",
    ];

    private static readonly string[] PieceLetters = ["", "N", "B", "R", "Q", "K"];

    private static readonly string[] PromotionSuffixes = ["", "=Q", "=R", "=B", "=N"];

    private static readonly string[] CastleTokens = ["O-O", "O-O-O", "0-0", "0-0-0"];

    private static readonly string[] MalformedTokens =
    [
        "", "+", "#!?", "x", "e", "xe", "=", "e8=", "e8=K", "g1=K", "Nd2=Q", "e9", "i4", "o-o", "Pe4",
        "Nzd2", "N9d2", "Nbbd2", "N11d2", "Nb1b2d2", "ed3", "xd3", "Nd2", "N1d2", "Nbd2", "Nb1d2", "Nxd2",
        "g1", "g1=Q", "gxh1", "gxh1=Q", "fxg1=Q", "O-O", "O-O-O+", "0-0", "0-0-0#",
    ];

    private static readonly string[] ErrorMessages =
    [
        "Invalid SAN token. (Parameter 'san')",
        "Invalid SAN promotion. (Parameter 'san')",
        "Invalid SAN promotion. (Parameter 'token')",
        "Invalid SAN square. (Parameter 'squareToken')",
        "Invalid SAN disambiguation. (Parameter 'san')",
        "Invalid SAN pawn move. (Parameter 'san')",
        "Invalid SAN pawn capture. (Parameter 'san')",
        "No legal move matches SAN '<san>'. (Parameter 'san')",
        "SAN '<san>' is ambiguous. (Parameter 'san')",
        "No legal castling move available. (Parameter 'position')",
    ];

    [Test]
    public async Task MatchMove_SanVariantsInPerftPositionsAndTheirChildren_AgreesWithLegalMoveFilter()
    {
        var mismatches = new List<string>();
        foreach (var fen in PerftFens)
        {
            var game = new Game(Fen.Parse(fen));
            var legalMoves = LegalMoves(game.Position);
            CompareWithLegalMoveFilter(game.Position, SanVariants(game.Position, legalMoves), mismatches);
            foreach (var move in legalMoves)
            {
                game.MakeMoveUnchecked(move);
                CompareWithLegalMoveFilter(game.Position, SanVariants(game.Position, LegalMoves(game.Position)), mismatches);
                game.UndoMove();
            }
        }

        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task MatchMove_SanVariantsInChess960PerftPositions_AgreesWithLegalMoveFilter()
    {
        var mismatches = new List<string>();
        foreach (var reference in Chess960PerftCase.All())
        {
            var position = Fen.Parse(reference().Fen);
            CompareWithLegalMoveFilter(position, SanVariants(position, LegalMoves(position)), mismatches);
        }

        await Assert.That(mismatches).IsEmpty();
    }

    [Test]
    public async Task MatchMove_MalformedSan_ThrowsEveryErrorTheLegalMoveFilterThrows()
    {
        var mismatches = new List<string>();
        var errors = new HashSet<string>();
        foreach (var fen in (string[])["4k3/8/8/8/8/8/8/1N2KN2 w - - 0 1", "n1n5/PPPk4/8/8/8/8/4Kppp/5N1N b - - 0 1"])
        {
            var position = Fen.Parse(fen);
            foreach (var (san, error) in CompareWithLegalMoveFilter(position, MalformedTokens, mismatches))
            {
                errors.Add(san.Length == 0 ? error : error.Replace($"'{san}'", "'<san>'"));
            }
        }

        await Assert.That(mismatches).IsEmpty();
        await Assert.That(errors).IsEquivalentTo(ErrorMessages);
    }

    private static Move[] LegalMoves(Position position)
    {
        Span<Move> moves = stackalloc Move[MoveGeneration.MaxLegalMoves];
        return moves[..MoveGeneration.GenerateLegalMoves(position, moves)].ToArray();
    }

    private static HashSet<string> SanVariants(Position position, Move[] legalMoves)
    {
        var variants = new HashSet<string>(CastleTokens, StringComparer.Ordinal);
        foreach (var move in legalMoves)
        {
            var san = San.Format(position, move);
            variants.Add(san);
            variants.Add(san.TrimEnd('+', '#') + "!?");

            var from = move.From.ToString();
            var to = move.To.ToString();
            if (move.SpecialMoveType is SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle)
            {
                variants.Add("K" + to);
                variants.Add("Kx" + to);
                variants.Add("K" + from + to);
                continue;
            }

            var letter = PieceLetters[((int)move.PieceType - 1) % PieceLetters.Length];
            var capture = move.IsCapture ? "x" : "";
            var toggledCapture = move.IsCapture ? "" : "x";
            var promotion = move.PromotedPieceType switch
            {
                PromotedPieceType.Queen => "=Q",
                PromotedPieceType.Rook => "=R",
                PromotedPieceType.Bishop => "=B",
                PromotedPieceType.Knight => "=N",
                _ => "",
            };
            var file = from[..1];
            var wrongFile = (char)('a' + (from[0] - 'a' + 1) % 8);
            var wrongRank = (char)('1' + (from[1] - '1' + 1) % 8);
            foreach (var disambiguation in (string[])["", file, from[1..], from, wrongFile.ToString(), wrongRank.ToString()])
            {
                variants.Add(letter + disambiguation + capture + to + promotion);
            }

            variants.Add(letter + file + toggledCapture + to + promotion);
            var pawnFile = move.IsCapture ? file : "";
            foreach (var otherLetter in PieceLetters)
            {
                variants.Add(otherLetter + (otherLetter.Length == 0 ? pawnFile : "") + capture + to);
            }

            if (letter.Length == 0)
            {
                foreach (var otherPromotion in PromotionSuffixes)
                {
                    variants.Add(pawnFile + capture + to + otherPromotion);
                }
            }
        }

        return variants;
    }

    private static List<(string San, string Error)> CompareWithLegalMoveFilter(
        Position position,
        IEnumerable<string> sans,
        List<string> mismatches)
    {
        var errors = new List<(string San, string Error)>();
        foreach (var san in sans)
        {
            var expected = Resolve(() => LegalMoveFilter.MatchMove(position, san));
            var actual = Resolve(() => SanParser.MatchMove(position, san));
            if (actual != expected)
            {
                mismatches.Add($"{Fen.Format(position)} '{san}': expected {expected}, got {actual}");
            }

            if (expected.Error is not null)
            {
                errors.Add((san, expected.Error));
            }
        }

        return errors;
    }

    private static (Move Move, string? Error) Resolve(Func<Move> matchMove)
    {
        try
        {
            return (matchMove(), null);
        }
        catch (ArgumentException exception)
        {
            return (Move.NullMove, exception.Message);
        }
    }
}

file static class LegalMoveFilter
{
    internal static Move MatchMove(Position position, ReadOnlySpan<char> san)
    {
        var trimmed = TrimAnnotations(san);
        if (trimmed.IsEmpty)
        {
            throw new ArgumentException("Invalid SAN token.", nameof(san));
        }

        if (TryParseCastle(trimmed, out var castleType))
        {
            return MatchCastleMove(position, castleType);
        }

        var promotion = PromotedPieceType.None;
        var promotionIndex = trimmed.IndexOf('=');
        if (promotionIndex >= 0)
        {
            if (promotionIndex + 1 >= trimmed.Length)
            {
                throw new ArgumentException("Invalid SAN promotion.", nameof(san));
            }

            promotion = ParsePromotion(trimmed[promotionIndex + 1]);
            trimmed = trimmed[..promotionIndex];
        }

        var isCapture = trimmed.IndexOf('x') >= 0;
        Span<char> cleanedBuffer = stackalloc char[trimmed.Length];
        var cleanedLength = 0;
        foreach (var ch in trimmed)
        {
            if (ch != 'x')
            {
                cleanedBuffer[cleanedLength++] = ch;
            }
        }

        var cleaned = cleanedBuffer[..cleanedLength];
        if (cleaned.Length < 2)
        {
            throw new ArgumentException("Invalid SAN token.", nameof(san));
        }

        var pieceType = PieceType.None;
        var startIndex = 0;
        if (IsPieceLetter(cleaned[0], out var pieceLetter))
        {
            pieceType = GetPieceType(pieceLetter, position.WhiteToMove);
            startIndex = 1;
        }
        else
        {
            pieceType = position.WhiteToMove ? PieceType.WhitePawn : PieceType.BlackPawn;
        }

        var destinationSpan = cleaned[^2..];
        var destination = ParseSquare(destinationSpan);
        var disambiguation = cleaned.Slice(startIndex, cleaned.Length - startIndex - 2);
        var fromFile = -1;
        var fromRank = -1;
        if (disambiguation.Length == 1)
        {
            var disambiguationChar = disambiguation[0];
            if (disambiguationChar is >= 'a' and <= 'h')
            {
                fromFile = disambiguationChar - 'a';
            }
            else if (disambiguationChar is >= '1' and <= '8')
            {
                fromRank = disambiguationChar - '1';
            }
            else
            {
                throw new ArgumentException("Invalid SAN disambiguation.", nameof(san));
            }
        }
        else if (disambiguation.Length == 2)
        {
            var fileChar = disambiguation[0];
            var rankChar = disambiguation[1];
            if (fileChar is not (>= 'a' and <= 'h') || rankChar is not (>= '1' and <= '8'))
            {
                throw new ArgumentException("Invalid SAN disambiguation.", nameof(san));
            }

            fromFile = fileChar - 'a';
            fromRank = rankChar - '1';
        }
        else if (disambiguation.Length > 2)
        {
            throw new ArgumentException("Invalid SAN disambiguation.", nameof(san));
        }

        if (promotion != PromotedPieceType.None && pieceType != (position.WhiteToMove ? PieceType.WhitePawn : PieceType.BlackPawn))
        {
            throw new ArgumentException("Invalid SAN promotion.", nameof(san));
        }

        if (pieceType == (position.WhiteToMove ? PieceType.WhitePawn : PieceType.BlackPawn) && !isCapture && disambiguation.Length > 0)
        {
            throw new ArgumentException("Invalid SAN pawn move.", nameof(san));
        }

        if (pieceType == (position.WhiteToMove ? PieceType.WhitePawn : PieceType.BlackPawn) && isCapture && disambiguation.Length == 0)
        {
            throw new ArgumentException("Invalid SAN pawn capture.", nameof(san));
        }

        Span<Move> moves = stackalloc Move[218];
        var moveCount = MoveGeneration.GenerateLegalMoves(position, moves);
        var matches = 0;
        var matchedMove = Move.NullMove;
        for (var i = 0; i < moveCount; i++)
        {
            var move = moves[i];
            if (move.PieceType != pieceType || move.IsCastleAmbiguousBySquares)
            {
                continue;
            }

            if (move.To != destination)
            {
                continue;
            }

            if (move.IsCapture != isCapture)
            {
                continue;
            }

            if (promotion == PromotedPieceType.None)
            {
                if (move.PromotedPieceType != PromotedPieceType.None)
                {
                    continue;
                }
            }
            else if (move.PromotedPieceType != promotion)
            {
                continue;
            }

            if (fromFile >= 0 && ((int)move.From % 8) != fromFile)
            {
                continue;
            }

            if (fromRank >= 0 && ((int)move.From / 8) != fromRank)
            {
                continue;
            }

            matchedMove = move;
            matches++;
            if (matches > 1)
            {
                break;
            }
        }

        if (matches == 1)
        {
            return matchedMove;
        }

        throw new ArgumentException(matches == 0
            ? $"No legal move matches SAN '{san.ToString()}'."
            : $"SAN '{san.ToString()}' is ambiguous.",
            nameof(san));
    }

    private static ReadOnlySpan<char> TrimAnnotations(ReadOnlySpan<char> token)
    {
        while (!token.IsEmpty)
        {
            var last = token[^1];
            if (last is '+' or '#' or '!' or '?')
            {
                token = token[..^1];
                continue;
            }

            break;
        }

        return token;
    }

    private static bool TryParseCastle(ReadOnlySpan<char> san, out SpecialMoveType castleType)
    {
        if (san.Equals("O-O", StringComparison.Ordinal) || san.Equals("0-0", StringComparison.Ordinal))
        {
            castleType = SpecialMoveType.ShortCastle;
            return true;
        }

        if (san.Equals("O-O-O", StringComparison.Ordinal) || san.Equals("0-0-0", StringComparison.Ordinal))
        {
            castleType = SpecialMoveType.LongCastle;
            return true;
        }

        castleType = SpecialMoveType.None;
        return false;
    }

    private static Move MatchCastleMove(Position position, SpecialMoveType castleType)
    {
        Span<Move> moves = stackalloc Move[218];
        var moveCount = MoveGeneration.GenerateLegalMoves(position, moves);
        for (var i = 0; i < moveCount; i++)
        {
            var move = moves[i];
            if (move.SpecialMoveType == castleType)
            {
                return move;
            }
        }

        throw new ArgumentException("No legal castling move available.", nameof(position));
    }

    private static bool IsPieceLetter(char token, out char piece)
    {
        if (token is 'N' or 'B' or 'R' or 'Q' or 'K')
        {
            piece = token;
            return true;
        }

        piece = '\0';
        return false;
    }

    private static PieceType GetPieceType(char piece, bool isWhite)
    {
        return piece switch
        {
            'N' => isWhite ? PieceType.WhiteKnight : PieceType.BlackKnight,
            'B' => isWhite ? PieceType.WhiteBishop : PieceType.BlackBishop,
            'R' => isWhite ? PieceType.WhiteRook : PieceType.BlackRook,
            'Q' => isWhite ? PieceType.WhiteQueen : PieceType.BlackQueen,
            'K' => isWhite ? PieceType.WhiteKing : PieceType.BlackKing,
            _ => throw new ArgumentOutOfRangeException(nameof(piece), piece, "Invalid SAN piece."),
        };
    }

    private static PromotedPieceType ParsePromotion(char token)
    {
        return token switch
        {
            'Q' => PromotedPieceType.Queen,
            'R' => PromotedPieceType.Rook,
            'B' => PromotedPieceType.Bishop,
            'N' => PromotedPieceType.Knight,
            _ => throw new ArgumentException("Invalid SAN promotion.", nameof(token)),
        };
    }

    private static Square ParseSquare(ReadOnlySpan<char> squareToken)
    {
        if (squareToken.Length != 2)
        {
            throw new ArgumentException("Invalid SAN square.", nameof(squareToken));
        }

        var file = squareToken[0];
        var rank = squareToken[1];
        if (file is not (>= 'a' and <= 'h') || rank is not (>= '1' and <= '8'))
        {
            throw new ArgumentException("Invalid SAN square.", nameof(squareToken));
        }

        return SquareExtensions.FromRankFile(rank - '1', file - 'a');
    }
}
