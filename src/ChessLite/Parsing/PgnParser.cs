using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class PgnParser
{
    internal static bool TryParse(ReadOnlySpan<char> pgn, [NotNullWhen(true)] out PgnRecord? record, out PgnError error)
    {
        var headers = new Dictionary<string, string>(StringComparer.Ordinal);
        var index = 0;
        error = default;
        var status = PgnLexer.ReadTagSection(pgn, ref index, headers, ref error, skipEscapeLines: true);
        if (status == PgnTagSectionStatus.UnclosedTag && error.IsNone)
        {
            error = PgnLexer.InvalidTag(pgn, index);
        }

        if (!error.IsNone)
        {
            record = null;
            return false;
        }

        return TryBuild(headers, pgn, index, skipEscapeLines: true, out record, out error);
    }

    internal static bool TryBuild(
        Dictionary<string, string> headers,
        ReadOnlySpan<char> pgn,
        int movetextStart,
        bool skipEscapeLines,
        [NotNullWhen(true)] out PgnRecord? record,
        out PgnError error)
    {
        var builder = new RecordBuilder(headers, pgn, movetextStart, skipEscapeLines);
        return builder.TryBuild(out record, out error);
    }

    private ref struct RecordBuilder
    {
        private readonly ReadOnlySpan<char> _pgn;
        private readonly Dictionary<string, string> _headers;
        private readonly PgnMainline _mainline;
        private readonly bool _skipEscapeLines;
        private PgnError _error;
        private int _index;

        internal RecordBuilder(Dictionary<string, string> headers, ReadOnlySpan<char> pgn, int movetextStart, bool skipEscapeLines)
        {
            _pgn = pgn;
            _headers = headers;
            _mainline = PgnMainline.Rent();
            _skipEscapeLines = skipEscapeLines;
            _error = default;
            _index = movetextStart;
        }

        private readonly int Plies => _mainline.PlyCount;

        internal bool TryBuild([NotNullWhen(true)] out PgnRecord? record, out PgnError error)
        {
            if (!TrySetUpInitialPosition(out var initialPosition)
                || !TryParseMoveText(out var movetextResult)
                || !TryNormalizeResult(movetextResult, out var result))
            {
                _mainline.Return();
                record = null;
                error = _error;
                return false;
            }

            record = new PgnRecord(
                initialPosition,
                _mainline.Position.Clone(),
                _mainline.ToMoves(),
                _headers,
                result,
                _mainline.ToComments(_pgn));
            _mainline.Return();
            error = default;
            return true;
        }

        private bool TrySetUpInitialPosition([NotNullWhen(true)] out Position? initialPosition)
        {
            initialPosition = null;
            if (!_headers.TryGetValue("FEN", out var fen))
            {
                _headers.Remove("SetUp");
                initialPosition = PgnHeader.StartingPosition.Clone();
                _mainline.Position.CopyFrom(initialPosition);
                return true;
            }

            if (!FenParser.TryParse(fen, out var positionBuilder))
            {
                return Fail(PgnError.Syntax($"Invalid PGN FEN tag '{fen}'."));
            }

            if (!positionBuilder.TryBuild(out initialPosition, out var positionErrors))
            {
                return Fail(PgnError.InvalidPosition(positionErrors));
            }

            _mainline.Position.CopyFrom(initialPosition);
            PgnHeader.NormalizeSetUp(_headers, initialPosition);
            return true;
        }

        private bool TryParseMoveText(out PgnResult? result)
        {
            result = null;
            while (true)
            {
                var token = PgnLexer.Next(_pgn, ref _index, _skipEscapeLines);
                switch (token.Kind)
                {
                    case PgnTokenKind.End:
                        return true;
                    case PgnTokenKind.UnclosedComment:
                        return FailAt("Unterminated PGN comment", token);
                    case PgnTokenKind.BraceComment or PgnTokenKind.LineComment:
                        _mainline.AddComment(_pgn, token.BodyStart, token.BodyEnd);
                        break;
                    case PgnTokenKind.VariationStart:
                        if (!TrySkipVariation(token))
                        {
                            return false;
                        }

                        break;
                    case PgnTokenKind.VariationEnd:
                        return FailAt("Unexpected PGN variation end", token);
                    case PgnTokenKind.Nag:
                        var digits = _pgn[(token.Start + 1)..token.End];
                        if (digits.ContainsAnyExceptInRange('0', '9')
                            || !byte.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                        {
                            return FailAt("Invalid PGN NAG", token);
                        }

                        break;
                    case PgnTokenKind.OpenBracket:
                        return FailAt("Unexpected PGN tag", token);
                    case PgnTokenKind.Result:
                        result = token.Result;
                        return TryValidateEndOfRecord(token);
                    case PgnTokenKind.Symbol:
                        if (!TryPlayMove(token.Body(_pgn)))
                        {
                            return false;
                        }

                        break;
                }
            }
        }

        private bool TryPlayMove(ReadOnlySpan<char> symbol)
        {
            var written = StripMoveNumber(symbol);
            var san = SanParser.TrimAnnotations(written);
            if (san.IsEmpty)
            {
                return true;
            }

            if (!SanParser.TryMatch(_mainline.Position, san, out var move, out var sanError))
            {
                return Fail(PgnError.Syntax($"SAN '{written}' at ply {Plies + 1} {SanParser.Describe(sanError)}."));
            }

            _mainline.Play(move);
            return true;
        }

        private bool TryValidateEndOfRecord(PgnToken resultToken)
        {
            while (true)
            {
                var token = PgnLexer.Next(_pgn, ref _index, _skipEscapeLines);
                switch (token.Kind)
                {
                    case PgnTokenKind.End:
                        return true;
                    case PgnTokenKind.BraceComment or PgnTokenKind.LineComment:
                        break;
                    case PgnTokenKind.UnclosedComment:
                        return FailAt("Unterminated PGN comment", token);
                    default:
                        return Fail(PgnError.Syntax(
                            $"Unexpected PGN text '{Text(token)}' after the result '{Text(resultToken)}'."));
                }
            }
        }

        private bool TrySkipVariation(PgnToken variationStart)
        {
            var depth = 1;
            while (true)
            {
                var token = PgnLexer.Next(_pgn, ref _index, _skipEscapeLines);
                switch (token.Kind)
                {
                    case PgnTokenKind.VariationStart:
                        depth++;
                        break;
                    case PgnTokenKind.VariationEnd:
                        depth--;
                        if (depth == 0)
                        {
                            return true;
                        }

                        break;
                    case PgnTokenKind.UnclosedComment:
                        return FailAt("Unterminated PGN comment", token);
                    case PgnTokenKind.End:
                        return FailAt("Unterminated PGN variation", variationStart);
                }
            }
        }

        private bool TryNormalizeResult(PgnResult? movetextResult, out PgnResult result)
        {
            if (_headers.TryGetValue("Result", out var headerValue))
            {
                if (!PgnResultCodec.TryParse(headerValue, out result))
                {
                    return Fail(PgnError.Syntax($"Invalid PGN Result tag '{headerValue}'."));
                }

                if (movetextResult is not null && result != movetextResult)
                {
                    return Fail(PgnError.Syntax(
                        $"PGN Result tag '{headerValue}' does not match the movetext result '{PgnResultCodec.Format(movetextResult.Value)}'."));
                }

                return true;
            }

            result = movetextResult ?? PgnResult.Unknown;
            _headers.Add("Result", PgnResultCodec.Format(result));
            return true;
        }

        private bool FailAt(string description, PgnToken token)
        {
            var where = Plies == 0 ? "before the first move" : $"after ply {Plies}";
            return Fail(PgnError.Syntax($"{description} '{Text(token)}' {where}."));
        }

        private bool Fail(PgnError error)
        {
            _error = error;
            return false;
        }

        private readonly ReadOnlySpan<char> Text(PgnToken token) =>
            token.Kind == PgnTokenKind.UnclosedComment ? _pgn.Slice(token.Start, 1) : _pgn[token.Start..token.End];

        private static ReadOnlySpan<char> StripMoveNumber(ReadOnlySpan<char> token)
        {
            var index = 0;
            while (index < token.Length && char.IsAsciiDigit(token[index]))
            {
                index++;
            }

            if (index == 0)
            {
                return token;
            }

            var dotIndex = index;
            while (dotIndex < token.Length && token[dotIndex] == '.')
            {
                dotIndex++;
            }

            if (dotIndex == index)
            {
                return token;
            }

            return token[dotIndex..];
        }

    }
}
