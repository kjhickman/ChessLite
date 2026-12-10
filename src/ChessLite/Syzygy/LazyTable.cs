namespace ChessLite.Syzygy;

internal sealed class LazyTable<T>(Func<T> open, TimeProvider clock) : IDisposable
    where T : SyzygyTable
{
    private const long RetryDelaySeconds = 1;
    private const long Never = long.MaxValue;

    private readonly Lock _opening = new();
    private volatile T? _table;
    private long _nextOpenAttempt = long.MinValue;

    public T? Table => _table ?? (clock.GetTimestamp() < Volatile.Read(ref _nextOpenAttempt) ? null : OpenOnce());

    public void Dispose() => _table?.Dispose();

    private T? OpenOnce()
    {
        lock (_opening)
        {
            if (_table is null && clock.GetTimestamp() >= _nextOpenAttempt)
            {
                try
                {
                    _table = open();
                }
                catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or OverflowException)
                {
                    var afterRetryDelay = clock.GetTimestamp() + RetryDelaySeconds * clock.TimestampFrequency;
                    Volatile.Write(ref _nextOpenAttempt, exception is IOException ? afterRetryDelay : Never);
                }
            }

            return _table;
        }
    }
}
