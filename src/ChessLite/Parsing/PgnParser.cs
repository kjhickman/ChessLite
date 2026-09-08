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
        private int _index;

        internal Parser(ReadOnlySpan<char> pgn)
        {
            _pgn = pgn;
            _headers = new Dictionary<string, string>(StringComparer.Ordinal);
            _game = new Game();
            _index = 0;
        }

        internal PgnRecord Parse()
        {
            ParseTags();
            var initialPosition = _game.Position.Clone();
            NormalizeSetup(initialPosition);
            var movetextResult = ParseMoveText();
            var result = NormalizeResult(movetextResult);
            return new PgnRecord(
                initialPosition,
                _game.Position.Clone(),
                _game.GetMoveHistory().ToArray(),
                _headers,
                result);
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
            while (_index < _pgn.Length)
            {
                SkipWhitespace();
                if (_index >= _pgn.Length)
                {
                    return null;
                }

                var current = _pgn[_index];
                if (current == '{')
                {
                    SkipBraceComment();
                    continue;
                }

                if (current == ';')
                {
                    SkipLineComment();
                    continue;
                }

                if (current == '(')
                {
                    SkipVariation();
                    continue;
                }

                if (current == '$')
                {
                    SkipNag();
                    continue;
                }

                if (current == '[')
                {
                    throw new ArgumentException("Unexpected tag in movetext.", nameof(_pgn));
                }

                var token = ReadToken();
                if (token.IsEmpty)
                {
                    continue;
                }

                if (PgnResultCodec.TryParse(token, out var result))
                {
                    ValidateEndOfRecord();
                    return result;
                }

                token = StripMoveNumber(token);
                if (token.IsEmpty)
                {
                    continue;
                }

                token = SanParser.TrimAnnotations(token);
                if (token.IsEmpty)
                {
                    continue;
                }

                var move = PgnParser.MatchSanMove(_game.Position, token);
                _game.MakeMoveUnchecked(move);
            }

            return null;
        }

        private void ValidateEndOfRecord()
        {
            while (_index < _pgn.Length)
            {
                SkipWhitespace();
                if (_index >= _pgn.Length)
                {
                    return;
                }

                if (_pgn[_index] == '{')
                {
                    SkipBraceComment();
                    continue;
                }

                if (_pgn[_index] == ';')
                {
                    SkipLineComment();
                    continue;
                }

                throw new ArgumentException("Unexpected content after PGN result.", nameof(_pgn));
            }
        }

        private ReadOnlySpan<char> ReadToken()
        {
            var start = _index;
            while (_index < _pgn.Length)
            {
                var current = _pgn[_index];
                if (char.IsWhiteSpace(current) || current is '{' or '(' or ';' or '$')
                {
                    break;
                }

                if (current == ')')
                {
                    throw new ArgumentException("Unexpected variation end.", nameof(_pgn));
                }

                if (current == '[')
                {
                    throw new ArgumentException("Unexpected tag in movetext.", nameof(_pgn));
                }

                _index++;
            }

            return _pgn[start.._index];
        }

        private void SkipWhitespace()
        {
            while (_index < _pgn.Length && char.IsWhiteSpace(_pgn[_index]))
            {
                _index++;
            }
        }

        private void SkipBraceComment()
        {
            _index++;
            var closeIndex = _pgn[_index..].IndexOf('}');
            if (closeIndex < 0)
            {
                throw new ArgumentException("Unterminated PGN comment.", nameof(_pgn));
            }

            _index += closeIndex + 1;
        }

        private void SkipLineComment()
        {
            _index++;
            while (_index < _pgn.Length)
            {
                var current = _pgn[_index];
                if (current == '\n')
                {
                    _index++;
                    return;
                }

                if (current == '\r')
                {
                    _index++;
                    if (_index < _pgn.Length && _pgn[_index] == '\n')
                    {
                        _index++;
                    }
                    return;
                }

                _index++;
            }
        }

        private void SkipVariation()
        {
            var depth = 0;
            while (_index < _pgn.Length)
            {
                var current = _pgn[_index];
                if (current == '(')
                {
                    depth++;
                    _index++;
                    continue;
                }

                if (current == ')')
                {
                    depth--;
                    _index++;
                    if (depth == 0)
                    {
                        return;
                    }
                    continue;
                }

                if (current == '{')
                {
                    SkipBraceComment();
                    continue;
                }

                if (current == ';')
                {
                    SkipLineComment();
                    continue;
                }

                _index++;
            }

            throw new ArgumentException("Unterminated PGN variation.", nameof(_pgn));
        }

        private void SkipNag()
        {
            _index++;
            while (_index < _pgn.Length && char.IsDigit(_pgn[_index]))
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
