using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class PgnParser
{
    internal static bool TryParse(
        ReadOnlySpan<char> pgn,
        bool describeErrors,
        [NotNullWhen(true)] out PgnRecord? record,
        out PgnError error)
    {
        Dictionary<string, string>? headers = null;
        var index = 0;
        error = default;
        var status = PgnLexer.ReadTagSection(pgn, ref index, ref headers, ref error, skipEscapeLines: true);
        if (status == PgnTagSectionStatus.UnclosedTag && error.IsNone)
        {
            error = PgnLexer.InvalidTag(pgn, index);
        }

        if (!error.IsNone)
        {
            record = null;
            return false;
        }

        return TryBuild(headers, headersShared: false, pgn, index, skipEscapeLines: true, describeErrors, out record, out error);
    }

    internal static bool TryBuild(
        Dictionary<string, string>? headers,
        bool headersShared,
        ReadOnlySpan<char> pgn,
        int movetextStart,
        bool skipEscapeLines,
        bool describeErrors,
        [NotNullWhen(true)] out PgnRecord? record,
        out PgnError error)
    {
        var builder = new RecordBuilder(headers, headersShared, pgn, movetextStart, skipEscapeLines, describeErrors);
        return builder.TryBuild(out record, out error);
    }

    private ref struct RecordBuilder
    {
        private readonly ReadOnlySpan<char> _pgn;
        private readonly PgnMainline _mainline;
        private readonly bool _skipEscapeLines;
        private readonly bool _describeErrors;
        private Dictionary<string, string>? _headers;
        private bool _headersShared;
        private PgnError _error;
        private int _index;

        internal RecordBuilder(
            Dictionary<string, string>? headers,
            bool headersShared,
            ReadOnlySpan<char> pgn,
            int movetextStart,
            bool skipEscapeLines,
            bool describeErrors)
        {
            _pgn = pgn;
            _headers = headers;
            _headersShared = headersShared;
            _mainline = PgnMainline.Rent();
            _skipEscapeLines = skipEscapeLines;
            _describeErrors = describeErrors;
            _error = default;
            _index = movetextStart;
        }

        private readonly int Plies => _mainline.PlyCount;

        internal bool TryBuild([NotNullWhen(true)] out PgnRecord? record, out PgnError error)
        {
            if (!TrySetUpInitialPosition(out var fenPosition)
                || !TryParseMoveText(out var movetextResult)
                || !TryNormalizeResult(movetextResult, out var result))
            {
                _mainline.Return();
                record = null;
                error = _error;
                return false;
            }

            record = new PgnRecord(
                fenPosition ?? PgnHeader.StartingPosition,
                _mainline.Position.Clone(),
                _mainline.ToMoves(),
                _headers,
                result,
                _mainline.ToComments(_pgn));
            _mainline.Return();
            error = default;
            return true;
        }

        private bool TrySetUpInitialPosition(out Position? fenPosition)
        {
            fenPosition = null;
            if (_headers is null)
            {
                _mainline.Position.CopyFrom(PgnHeader.StartingPosition);
                return true;
            }

            if (_headers.TryGetValue("FEN", out var fen))
            {
                if (!FenParser.TryParse(fen, out var positionBuilder))
                {
                    return Fail(_describeErrors ? PgnError.Syntax($"Invalid PGN FEN tag '{fen}'.") : PgnError.Undescribed);
                }

                if (!positionBuilder.TryBuild(out fenPosition, out var positionErrors))
                {
                    return Fail(PgnError.InvalidPosition(positionErrors));
                }
            }

            var initialPosition = fenPosition ?? PgnHeader.StartingPosition;
            _mainline.Position.CopyFrom(initialPosition);
            if (!PgnHeader.IsSetUpNormalized(_headers, initialPosition))
            {
                PgnHeader.NormalizeSetUp(WritableHeaders(), initialPosition);
            }

            return true;
        }

        [MemberNotNull(nameof(_headers))]
        private Dictionary<string, string> WritableHeaders()
        {
            if (_headers is null || _headersShared)
            {
                _headers = _headers is null
                    ? new Dictionary<string, string>(StringComparer.Ordinal)
                    : new Dictionary<string, string>(_headers, StringComparer.Ordinal);
                _headersShared = false;
            }

            return _headers;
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
                return Fail(_describeErrors
                    ? PgnError.Syntax($"SAN '{written}' at ply {Plies + 1} {SanParser.Describe(sanError)}.")
                    : PgnError.Undescribed);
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
                        return Fail(_describeErrors
                            ? PgnError.Syntax($"Unexpected PGN text '{Text(token)}' after the result '{Text(resultToken)}'.")
                            : PgnError.Undescribed);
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

        [MemberNotNullWhen(true, nameof(_headers))]
        private bool TryNormalizeResult(PgnResult? movetextResult, out PgnResult result)
        {
            if (_headers is not null && _headers.TryGetValue("Result", out var headerValue))
            {
                if (!PgnResultCodec.TryParse(headerValue, out result))
                {
                    return Fail(_describeErrors
                        ? PgnError.Syntax($"Invalid PGN Result tag '{headerValue}'.")
                        : PgnError.Undescribed);
                }

                if (movetextResult is not null && result != movetextResult)
                {
                    return Fail(_describeErrors
                        ? PgnError.Syntax(
                            $"PGN Result tag '{headerValue}' does not match the movetext result '{PgnResultCodec.Format(movetextResult.Value)}'.")
                        : PgnError.Undescribed);
                }

                return true;
            }

            result = movetextResult ?? PgnResult.Unknown;
            WritableHeaders().Add("Result", PgnResultCodec.Format(result));
            return true;
        }

        private bool FailAt(string description, PgnToken token)
        {
            if (!_describeErrors)
            {
                return Fail(PgnError.Undescribed);
            }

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
