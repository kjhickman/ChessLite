using ChessLite.Movement;
using ChessLite.State;

namespace ChessLite.Parsing;

internal sealed class PgnMainline
{
    private const int MaxCachedLength = 1024;

    [ThreadStatic]
    private static PgnMainline? t_cached;

    private Move[] _moves = new Move[GameHistory.DefaultCapacity];
    private CommentRange[] _comments = new CommentRange[16];
    private int _commentCount;

    private PgnMainline()
    {
    }

    internal Position Position { get; } = new(initializeStartingPosition: false);

    internal int PlyCount { get; private set; }

    internal static PgnMainline Rent()
    {
        var mainline = t_cached ?? new PgnMainline();
        t_cached = null;
        mainline.PlyCount = 0;
        mainline._commentCount = 0;
        return mainline;
    }

    internal void Return()
    {
        if (_moves.Length <= MaxCachedLength && _comments.Length <= MaxCachedLength)
        {
            t_cached = this;
        }
    }

    internal void Play(Move move)
    {
        if (PlyCount == _moves.Length)
        {
            Array.Resize(ref _moves, _moves.Length * 2);
        }

        _moves[PlyCount++] = move;
        MoveExecutor.MakeMove(Position, move);
    }

    internal void AddComment(ReadOnlySpan<char> source, int bodyStart, int bodyEnd)
    {
        var trimmed = source[bodyStart..bodyEnd].TrimStart();
        var length = trimmed.TrimEnd().Length;
        if (PlyCount == 0 || length == 0)
        {
            return;
        }

        if (_commentCount == _comments.Length)
        {
            Array.Resize(ref _comments, _comments.Length * 2);
        }

        _comments[_commentCount++] = new CommentRange(PlyCount - 1, bodyEnd - trimmed.Length, length);
    }

    internal Move[] ToMoves() => _moves.AsSpan(0, PlyCount).ToArray();

    internal string?[]? ToComments(ReadOnlySpan<char> source)
    {
        if (_commentCount == 0)
        {
            return null;
        }

        var comments = new string?[PlyCount];
        var ranges = _comments.AsSpan(0, _commentCount);
        while (!ranges.IsEmpty)
        {
            var ply = ranges[0].Ply;
            var count = 1;
            var length = ranges[0].Length;
            while (count < ranges.Length && ranges[count].Ply == ply)
            {
                length += 1 + ranges[count].Length;
                count++;
            }

            comments[ply] = count == 1
                ? new string(source.Slice(ranges[0].Start, length))
                : string.Create(length, new JoinedComment(source, ranges[..count]), JoinedComment.Write);
            ranges = ranges[count..];
        }

        return comments;
    }

    private readonly record struct CommentRange(int Ply, int Start, int Length);

    private readonly ref struct JoinedComment(ReadOnlySpan<char> source, ReadOnlySpan<CommentRange> ranges)
    {
        private readonly ReadOnlySpan<char> _source = source;
        private readonly ReadOnlySpan<CommentRange> _ranges = ranges;

        internal static void Write(Span<char> destination, JoinedComment comment)
        {
            var written = 0;
            foreach (var range in comment._ranges)
            {
                if (written > 0)
                {
                    destination[written++] = ' ';
                }

                comment._source.Slice(range.Start, range.Length).CopyTo(destination[written..]);
                written += range.Length;
            }
        }
    }
}
