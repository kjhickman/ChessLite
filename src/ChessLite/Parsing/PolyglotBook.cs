using System.Buffers.Binary;
using ChessLite.Syzygy;

namespace ChessLite.Parsing;

/// <summary>
/// Reads the moves a Polyglot opening book (<c>.bin</c>) stores for a position.
/// </summary>
/// <remarks>
/// <para>
/// Follows the Polyglot book format specification at <see href="https://hgm.nubati.net/book_format.html"/>: 16-byte
/// big-endian entries sorted by <see cref="Polyglot.Key"/>. The book is memory-mapped by <see cref="Open"/>, and a
/// lookup reads only the entries it needs.
/// </para>
/// <para>
/// One instance can be shared and read from many threads at once. A lookup only reads the position it is given, so
/// threads can look up the same object at once, but nothing may modify it during a call. Do not call
/// <see cref="Dispose"/> while a lookup is running.
/// </para>
/// </remarks>
public sealed class PolyglotBook : IDisposable
{
    private const int EntrySize = 16;
    private const int MoveOffset = 8;
    private const int WeightOffset = 10;
    private const int LearnOffset = 12;

    private readonly MappedFile? _file;
    private readonly long _entryCount;
    private bool _disposed;

    private PolyglotBook(MappedFile? file)
    {
        _file = file;
        _entryCount = file is null ? 0 : file.Length / EntrySize;
    }

    /// <summary>
    /// Opens a Polyglot opening book.
    /// </summary>
    /// <param name="path">The path of the book file.</param>
    /// <returns>The opened book. An empty file opens as a book with no entries.</returns>
    /// <remarks>
    /// The entries are not checked, so a book that is not sorted by key makes lookups miss entries rather than this
    /// method fail.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="FileNotFoundException">Thrown when the file does not exist.</exception>
    /// <exception cref="InvalidDataException">Thrown when the file's size is not a multiple of 16 bytes, the size of one entry.</exception>
    public static PolyglotBook Open(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (new FileInfo(path).Length == 0)
        {
            return new PolyglotBook(file: null);
        }

        var file = new MappedFile(path);
        if (file.Length % EntrySize != 0)
        {
            file.Dispose();
            throw new InvalidDataException($"The size of '{path}' is not a multiple of {EntrySize} bytes, so it is not a Polyglot book.");
        }

        return new PolyglotBook(file);
    }

    /// <summary>
    /// Writes every book entry for a position to the specified span, in the order the book stores them.
    /// </summary>
    /// <param name="position">The position to look up.</param>
    /// <param name="entries">
    /// The span to write the entries to. It needs room for every entry written, and <see cref="Move.MaxLegalMoves"/>
    /// entries suffice unless the book stores the same move for a position more than once.
    /// </param>
    /// <returns>The number of entries written, or zero if the book has no entry for the position.</returns>
    /// <remarks>
    /// Does not allocate. Each entry's move is decoded by <see cref="Polyglot.TryDecodeMove"/>, and entries whose move
    /// is malformed or not legal in <paramref name="position"/> are skipped. Entries of weight zero are written.
    /// Choosing a move by weight is left to the caller.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="position"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="entries"/> has no room for every entry written.</exception>
    /// <exception cref="ObjectDisposedException">Thrown when the book has been disposed.</exception>
    public int WriteEntries(Position position, Span<PolyglotEntry> entries)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(position);
        var key = Polyglot.Key(position);
        var written = 0;
        for (var index = FirstIndexAtOrAbove(key); index < _entryCount; index++)
        {
            var entry = EntryAt(index);
            if (BinaryPrimitives.ReadUInt64BigEndian(entry) != key)
            {
                break;
            }

            if (!Polyglot.TryDecodeMove(position, BinaryPrimitives.ReadUInt16BigEndian(entry[MoveOffset..]), out var move))
            {
                continue;
            }

            if (written == entries.Length)
            {
                throw new ArgumentException(
                    "The span has no room for every entry written. A span of Move.MaxLegalMoves entries suffices unless the book repeats a move.",
                    nameof(entries));
            }

            entries[written++] = new PolyglotEntry(
                move,
                BinaryPrimitives.ReadUInt16BigEndian(entry[WeightOffset..]),
                BinaryPrimitives.ReadUInt32BigEndian(entry[LearnOffset..]));
        }

        return written;
    }

    /// <summary>
    /// Unmaps the book. Lookups after this call throw <see cref="ObjectDisposedException"/>.
    /// Do not call while a lookup is running.
    /// </summary>
    public void Dispose()
    {
        _disposed = true;
        _file?.Dispose();
    }

    private long FirstIndexAtOrAbove(ulong key)
    {
        long low = 0;
        var high = _entryCount;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            if (BinaryPrimitives.ReadUInt64BigEndian(EntryAt(middle)) < key)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private unsafe ReadOnlySpan<byte> EntryAt(long index) => new(_file!.Start + index * EntrySize, EntrySize);
}
