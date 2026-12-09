using System.Text;
using ChessLite.Movement;
using ChessLite.State;

namespace ChessLite.Parsing;

internal static class PgnParser
{
    internal static PgnRecord Parse(ReadOnlySpan<char> pgn)
    {
        var parser = new Parser(pgn);
        return parser.Parse();
    }

    internal static Move MatchSanMove(Position position, ReadOnlySpan<char> san)
    {
        return SanParser.MatchMove(position, san);
    }

    private ref struct Parser
    {
        private readonly ReadOnlySpan<char> _pgn;
        private readonly Dictionary<string, string> _headers;
        private readonly Game _game;
        private PgnCommentBuilder _comments;
        private int _index;
        private int _plies;

        internal Parser(ReadOnlySpan<char> pgn)
        {
            _pgn = pgn;
            _headers = new Dictionary<string, string>(StringComparer.Ordinal);
            _game = new Game();
            _comments = default;
            _index = 0;
            _plies = 0;
        }

        internal PgnRecord Parse()
        {
            ParseTags();
            var initialPosition = _game.Position.Clone();
            NormalizeSetup(initialPosition);
            var movetextResult = ParseMoveText();
            var result = NormalizeResult(movetextResult);
            var mainline = _game.GetMoveHistory().ToArray();
            return new PgnRecord(
                initialPosition,
                _game.Position,
                mainline,
                _headers,
                result,
                _comments.ToArray(mainline.Length));
        }

        private void ParseTags()
        {
            SkipWhitespace();
            while (_index < _pgn.Length && _pgn[_index] == '[')
            {
                ParseTag();
                SkipWhitespace();
            }
        }

        private void ParseTag()
        {
            _index++;
            var nameStart = _index;
            while (_index < _pgn.Length && !char.IsWhiteSpace(_pgn[_index]) && _pgn[_index] != ']')
            {
                _index++;
            }

            if (_index == nameStart)
            {
                throw new ArgumentException("Invalid PGN tag.", nameof(_pgn));
            }

            var tagName = _pgn[nameStart.._index].ToString();
            SkipWhitespace();
            if (_index >= _pgn.Length || _pgn[_index] != '"')
            {
                throw new ArgumentException("Invalid PGN tag.", nameof(_pgn));
            }

            _index++;
            var valueBuilder = new StringBuilder();
            var terminated = false;
            while (_index < _pgn.Length)
            {
                var current = _pgn[_index++];
                if (current == '"')
                {
                    terminated = true;
                    break;
                }

                if (current != '\\')
                {
                    valueBuilder.Append(current);
                    continue;
                }

                if (_index >= _pgn.Length || _pgn[_index] is not ('\\' or '"'))
                {
                    throw new ArgumentException("Invalid PGN tag escape.", nameof(_pgn));
                }

                valueBuilder.Append(_pgn[_index++]);
            }

            if (!terminated)
            {
                throw new ArgumentException("Unterminated PGN tag.", nameof(_pgn));
            }

            SkipWhitespace();
            if (_index >= _pgn.Length || _pgn[_index] != ']')
            {
                throw new ArgumentException("Invalid PGN tag.", nameof(_pgn));
            }
            _index++;

            var value = valueBuilder.ToString();
            PgnHeader.Validate(tagName, value);

            if (!_headers.TryAdd(tagName, value))
            {
                throw new ArgumentException($"Duplicate PGN tag '{tagName}'.", nameof(_pgn));
            }

            if (tagName.Equals("FEN", StringComparison.Ordinal))
            {
                _game.ResetPositionOwned(Fen.Parse(value));
            }
        }

        private PgnResult? ParseMoveText()
        {
            while (true)
            {
                var token = PgnLexer.Next(_pgn, ref _index);
                switch (token.Kind)
                {
                    case PgnTokenKind.End:
                        return null;
                    case PgnTokenKind.UnclosedComment:
                        throw new ArgumentException("Unterminated PGN comment.", nameof(_pgn));
                    case PgnTokenKind.BraceComment or PgnTokenKind.LineComment:
                        AddComment(token.Body(_pgn));
                        break;
                    case PgnTokenKind.VariationStart:
                        SkipVariation();
                        break;
                    case PgnTokenKind.VariationEnd:
                        throw new ArgumentException("Unexpected variation end.", nameof(_pgn));
                    case PgnTokenKind.OpenBracket:
                        throw new ArgumentException("Unexpected tag in movetext.", nameof(_pgn));
                    case PgnTokenKind.Result:
                        ValidateEndOfRecord();
                        return token.Result;
                    case PgnTokenKind.Symbol:
                        PlayMove(token.Body(_pgn));
                        break;
                }
            }
        }

        private void PlayMove(ReadOnlySpan<char> symbol)
        {
            var san = SanParser.TrimAnnotations(StripMoveNumber(symbol));
            if (san.IsEmpty)
            {
                return;
            }

            var move = PgnParser.MatchSanMove(_game.Position, san);
            _game.MakeMoveUnchecked(move);
            _plies++;
        }

        private void AddComment(ReadOnlySpan<char> text)
        {
            if (_plies > 0)
            {
                _comments.Add(_plies - 1, text);
            }
        }

        private void ValidateEndOfRecord()
        {
            while (true)
            {
                var token = PgnLexer.Next(_pgn, ref _index);
                switch (token.Kind)
                {
                    case PgnTokenKind.End:
                        return;
                    case PgnTokenKind.BraceComment or PgnTokenKind.LineComment:
                        break;
                    case PgnTokenKind.UnclosedComment:
                        throw new ArgumentException("Unterminated PGN comment.", nameof(_pgn));
                    default:
                        throw new ArgumentException("Unexpected content after PGN result.", nameof(_pgn));
                }
            }
        }

        private void SkipVariation()
        {
            var depth = 1;
            while (true)
            {
                var token = PgnLexer.Next(_pgn, ref _index);
                switch (token.Kind)
                {
                    case PgnTokenKind.VariationStart:
                        depth++;
                        break;
                    case PgnTokenKind.VariationEnd:
                        depth--;
                        if (depth == 0)
                        {
                            return;
                        }

                        break;
                    case PgnTokenKind.UnclosedComment:
                        throw new ArgumentException("Unterminated PGN comment.", nameof(_pgn));
                    case PgnTokenKind.End:
                        throw new ArgumentException("Unterminated PGN variation.", nameof(_pgn));
                }
            }
        }

        private void SkipWhitespace()
        {
            while (_index < _pgn.Length && char.IsWhiteSpace(_pgn[_index]))
            {
                _index++;
            }
        }

        private PgnResult NormalizeResult(PgnResult? movetextResult)
        {
            if (_headers.TryGetValue("Result", out var headerValue))
            {
                if (!PgnResultCodec.TryParse(headerValue, out var headerResult))
                {
                    throw new ArgumentException("Invalid PGN result.", nameof(_pgn));
                }

                if (movetextResult is not null && headerResult != movetextResult)
                {
                    throw new ArgumentException("PGN Result tag does not match the movetext result.", nameof(_pgn));
                }

                return headerResult;
            }

            var result = movetextResult ?? PgnResult.Unknown;
            _headers.Add("Result", PgnResultCodec.Format(result));
            return result;
        }

        private void NormalizeSetup(Position initialPosition)
        {
            if (!_headers.ContainsKey("FEN"))
            {
                _headers.Remove("SetUp");
                return;
            }

            var initialFen = Fen.Format(initialPosition);
            if (initialFen.Equals(Constants.StartingPosition, StringComparison.Ordinal))
            {
                _headers.Remove("SetUp");
                _headers.Remove("FEN");
                return;
            }

            _headers["SetUp"] = "1";
            _headers["FEN"] = initialFen;
        }

        private static ReadOnlySpan<char> StripMoveNumber(ReadOnlySpan<char> token)
        {
            var index = 0;
            while (index < token.Length && char.IsDigit(token[index]))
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
