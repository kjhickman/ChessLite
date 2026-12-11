namespace ChessLite.Parsing;

internal sealed class PgnGameReader
{
    private char[] _buffer = new char[4096];
    private int _length;
    private int _scan;
    private GameState _state;
    private int _gameStart;
    private int _movetextOffset;
    private int _depth;
    private bool _openComment;
    private bool _openTag;
    private bool _previousLineBlank = true;
    private Dictionary<string, string> _headers = new(StringComparer.Ordinal);
    private PgnError _tagError;

    private enum GameState : byte
    {
        Seeking,
        Tags,
        Movetext,
    }

    internal static IEnumerable<PgnEntry> Read(TextReader reader)
    {
        var games = new PgnGameReader();
        while (reader.ReadLine() is { } line)
        {
            if (games.IsEscapeLine(line))
            {
                continue;
            }

            if (games.EndGameBeforeTagLine(line) is { } ended)
            {
                yield return ended;
            }

            games.Append(line);
            while (games.ScanToGameEnd() is { } completed)
            {
                yield return completed;
            }
        }

        if (games.TakeGame(games._length) is { } last)
        {
            yield return last;
        }
    }

    private bool IsEscapeLine(string line) => !_openComment && line.StartsWith('%');

    private PgnEntry? EndGameBeforeTagLine(string line)
    {
        var content = line.AsSpan().TrimStart();
        var startsTagSection = content.StartsWith('[') && !(_openComment && content.StartsWith("[%"));
        var atTopLevel = _state == GameState.Movetext && _depth == 0 && !_openComment;
        var endsGame = startsTagSection && (_previousLineBlank || atTopLevel);
        _previousLineBlank = content.IsEmpty;
        return endsGame ? TakeGame(_length) : null;
    }

    private void Append(string line)
    {
        var text = line.AsSpan();
        if (_openComment)
        {
            var close = text.IndexOf('}');
            _openComment = close < 0;
            if (_state == GameState.Seeking)
            {
                if (_openComment)
                {
                    return;
                }

                text = text[(close + 1)..];
            }
        }

        if (_openTag && text.IsWhiteSpace())
        {
            return;
        }

        var keepFrom = _state == GameState.Seeking ? _scan : _gameStart;
        if (keepFrom > 0)
        {
            _buffer.AsSpan(keepFrom, _length - keepFrom).CopyTo(_buffer);
            _length -= keepFrom;
            _scan -= keepFrom;
            _gameStart = 0;
        }

        var required = _length + text.Length + 1;
        if (required > _buffer.Length)
        {
            Array.Resize(ref _buffer, Math.Max(required, _buffer.Length * 2));
        }

        text.CopyTo(_buffer.AsSpan(_length));
        _length += text.Length;
        _buffer[_length++] = '\n';
    }

    private PgnEntry? ScanToGameEnd()
    {
        if (_openComment)
        {
            return null;
        }

        var text = _buffer.AsSpan(0, _length);
        while (true)
        {
            if (_state == GameState.Tags)
            {
                var status = PgnLexer.ReadTagSection(text, ref _scan, _headers, ref _tagError);
                _openTag = status == PgnTagSectionStatus.UnclosedTag;
                if (status != PgnTagSectionStatus.Complete)
                {
                    return null;
                }

                _movetextOffset = _scan - _gameStart;
                _state = GameState.Movetext;
            }

            var token = PgnLexer.Next(text, ref _scan);
            switch (token.Kind)
            {
                case PgnTokenKind.End:
                    return null;
                case PgnTokenKind.UnclosedComment:
                    _openComment = true;
                    if (_state == GameState.Seeking)
                    {
                        _scan = _length;
                    }

                    return null;
                case PgnTokenKind.BraceComment or PgnTokenKind.LineComment:
                    continue;
            }

            if (_state == GameState.Seeking)
            {
                _gameStart = token.Start;
                if (token.Kind == PgnTokenKind.OpenBracket)
                {
                    _scan = token.Start;
                    _state = GameState.Tags;
                    continue;
                }

                _movetextOffset = 0;
                _state = GameState.Movetext;
            }

            switch (token.Kind)
            {
                case PgnTokenKind.VariationStart:
                    _depth++;
                    break;
                case PgnTokenKind.VariationEnd when _depth > 0:
                    _depth--;
                    break;
                case PgnTokenKind.Result when _depth == 0:
                    return TakeGame(token.End);
            }
        }
    }

    private PgnEntry? TakeGame(int end)
    {
        PgnEntry? entry = null;
        if (_state != GameState.Seeking)
        {
            if (_openTag && _tagError.IsNone)
            {
                _tagError = PgnLexer.InvalidTag(_buffer.AsSpan(0, _length), _scan);
            }

            var text = new string(_buffer, _gameStart, end - _gameStart);
            var movetextStart = _state == GameState.Tags ? text.Length : _movetextOffset;
            entry = new PgnEntry(text, movetextStart, _headers, _tagError);
            _headers = new Dictionary<string, string>(StringComparer.Ordinal);
            _tagError = default;
        }

        _state = GameState.Seeking;
        _scan = end;
        _depth = 0;
        _openComment = false;
        _openTag = false;
        return entry;
    }
}
