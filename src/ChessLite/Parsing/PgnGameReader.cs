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
    private CommentState _comment;
    private bool _openTag;
    private bool _previousLineBlank = true;
    private Queue<string?>? _heldLines;
    private Dictionary<string, string>? _headers;
    private PgnError _tagError;

    private enum GameState : byte
    {
        Seeking,
        Tags,
        Movetext,
    }

    private enum CommentState : byte
    {
        Closed,
        Open,
        Held,
    }

    internal static IEnumerable<PgnEntry> Read(TextReader reader)
    {
        var games = new PgnGameReader();
        while (games.NextLine(reader) is { } line)
        {
            if (games._comment == CommentState.Closed && PgnLexer.IsEscapeLine(line, 0))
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

    private string? NextLine(TextReader reader)
    {
        while (true)
        {
            if (_heldLines is { Count: > 0 } heldLines && _comment != CommentState.Held)
            {
                return heldLines.Dequeue();
            }

            var line = reader.ReadLine();
            if (_comment == CommentState.Closed || !HoldsBack(line))
            {
                return line;
            }
        }
    }

    private bool HoldsBack(string? line)
    {
        if (_comment == CommentState.Open)
        {
            if (!MayStartGame(line))
            {
                return false;
            }

            _comment = CommentState.Held;
        }

        var heldLines = _heldLines ??= new Queue<string?>();
        var text = line.AsSpan();
        var brace = text.IndexOfAny('{', '}');
        if (brace >= 0 && text[brace] == '}')
        {
            _comment = CommentState.Open;
            while (heldLines.TryDequeue(out var held))
            {
                Append(held);
            }

            return false;
        }

        var abandonsComment = line is null || brace >= 0 || (heldLines.Count > 0 && MayStartGame(line));
        heldLines.Enqueue(line);
        if (abandonsComment)
        {
            _comment = CommentState.Closed;
            _previousLineBlank = true;
        }
        else
        {
            _previousLineBlank = text.TrimStart().IsEmpty;
        }

        return true;
    }

    private bool MayStartGame(string? line)
    {
        var content = line.AsSpan().TrimStart();
        return _previousLineBlank && content.StartsWith('[') && !content.StartsWith("[%");
    }

    private PgnEntry? EndGameBeforeTagLine(string line)
    {
        var content = line.AsSpan().TrimStart();
        var startsTagSection = _comment == CommentState.Closed && content.StartsWith('[');
        var atTopLevel = _state == GameState.Movetext && _depth == 0;
        var endsGame = startsTagSection && (_previousLineBlank || atTopLevel);
        _previousLineBlank = content.IsEmpty;
        return endsGame ? TakeGame(_length) : null;
    }

    private void Append(ReadOnlySpan<char> text)
    {
        if (_comment == CommentState.Open)
        {
            var close = text.IndexOf('}');
            _comment = close < 0 ? CommentState.Open : CommentState.Closed;
            if (_state == GameState.Seeking)
            {
                if (close < 0)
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
        if (_comment != CommentState.Closed)
        {
            return null;
        }

        var text = _buffer.AsSpan(0, _length);
        while (true)
        {
            if (_state == GameState.Tags)
            {
                var status = PgnLexer.ReadTagSection(text, ref _scan, ref _headers, ref _tagError, skipEscapeLines: false);
                _openTag = status == PgnTagSectionStatus.UnclosedTag;
                if (status != PgnTagSectionStatus.Complete)
                {
                    return null;
                }

                _movetextOffset = _scan - _gameStart;
                _state = GameState.Movetext;
            }

            var token = PgnLexer.Next(text, ref _scan, skipEscapeLines: false);
            switch (token.Kind)
            {
                case PgnTokenKind.End:
                    return null;
                case PgnTokenKind.UnclosedComment:
                    _comment = CommentState.Open;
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

            var movetextStart = _state == GameState.Tags ? end : _gameStart + _movetextOffset;
            var headers = _headers is { Count: > 0 } ? new Dictionary<string, string>(_headers, StringComparer.Ordinal) : null;
            _headers?.Clear();
            entry = new PgnEntry(new string(_buffer, movetextStart, end - movetextStart), headers, _tagError);
            _tagError = default;
        }

        _state = GameState.Seeking;
        _scan = end;
        _depth = 0;
        _comment = CommentState.Closed;
        _openTag = false;
        return entry;
    }
}
