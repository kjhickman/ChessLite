using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ChessLite.Syzygy;

namespace ChessLite.Parsing;

/// <summary>
/// Reads the moves a Polyglot opening book (<c>.bin</c>) stores for a position.
/// </summary>
/// <remarks>
/// <para>
/// Follows the Polyglot book format specification at <see href="https://hgm.nubati.net/book_format.html"/>: 16-byte
/// big-endian entries sorted by <see cref="Polyglot.Key"/>. A book comes from one of two factories:
/// </para>
/// <list type="bullet">
/// <item><description>
/// <see cref="Open"/> memory-maps the file, so a lookup reads only the entries it needs. The file stays mapped until
/// <see cref="Dispose"/>, and on Windows it cannot be replaced or deleted until then.
/// </description></item>
/// <item><description>
/// <see cref="Load"/> reads the whole book from a stream into memory and checks the key order and the entries per key,
/// so a lookup never misses an entry the book stores. The book holds no file or mapping, so the file can be replaced
/// or deleted at once, and the book needs no disposal.
/// </description></item>
/// </list>
/// <para>
/// One instance can be shared and read from many threads at once. A lookup only reads the position it is given, so
/// threads can look up the same object at once, but nothing may modify it during a call. Do not call
/// <see cref="Dispose"/> while a lookup is running.
/// </para>
/// <para>
/// <see cref="PolyglotBookBuilder"/> writes books.
/// </para>
/// </remarks>
/// <seealso cref="PolyglotBookBuilder"/>
public sealed unsafe class PolyglotBook : IDisposable
{
    private const int EntrySize = Polyglot.EntrySize;
    private const int MoveOffset = 8;
    private const int WeightOffset = 10;
    private const int LearnOffset = 12;
    private const int CopyChunkSize = 1 << 16;

    private readonly MappedFile? _file;
    private readonly byte[]? _pinnedBytes;
    private readonly byte* _start;
    private readonly long _entryCount;
    private bool _disposed;

    private PolyglotBook(MappedFile file)
    {
        _file = file;
        _start = file.Start;
        _entryCount = file.Length / EntrySize;
    }

    private PolyglotBook(byte[] pinnedBytes)
    {
        _pinnedBytes = pinnedBytes;
        _start = (byte*)Unsafe.AsPointer(ref MemoryMarshal.GetArrayDataReference(pinnedBytes));
        _entryCount = pinnedBytes.Length / EntrySize;
    }

    /// <summary>
    /// Opens a Polyglot opening book by memory-mapping it.
    /// </summary>
    /// <param name="path">The path of the book file.</param>
    /// <returns>The opened book. An empty file opens as a book with no entries.</returns>
    /// <remarks>
    /// The entries are not checked, so a book that is not sorted by key makes lookups miss entries rather than this
    /// method fail. <see cref="Load"/> checks the key order and the entries per key.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="FileNotFoundException">Thrown when the file does not exist.</exception>
    /// <exception cref="InvalidDataException">Thrown when the file's size is not a multiple of 16 bytes, the size of one entry.</exception>
    public static PolyglotBook Open(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (new FileInfo(path).Length == 0)
        {
            return new PolyglotBook(GC.AllocateUninitializedArray<byte>(0, pinned: true));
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
    /// Reads a whole Polyglot opening book from a stream into memory and checks it.
    /// </summary>
    /// <param name="stream">The stream to read, from its current position to its end. It is not closed or disposed.</param>
    /// <returns>The book. A stream with no bytes left gives a book with no entries.</returns>
    /// <remarks>
    /// <para>
    /// The book keeps a copy of the bytes and no reference to <paramref name="stream"/>, so a file it was read from can
    /// be replaced or deleted while the book is in use. Disposing the book is optional: it frees nothing the garbage
    /// collector would not, and only makes later lookups throw.
    /// </para>
    /// <para>
    /// Unlike <see cref="Open"/>, it checks that the keys are in order and that no key holds more than
    /// <see cref="Move.MaxLegalMoves"/> entries, so a lookup never misses an entry the book stores for the position.
    /// Moves and weights are not checked; <see cref="WriteEntries"/> skips entries whose move is malformed or illegal.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="stream"/> cannot read.</exception>
    /// <exception cref="InvalidDataException">
    /// Thrown when the bytes left are not a multiple of 16, the size of one entry; when a key is less than the key before
    /// it; when one key holds more than <see cref="Move.MaxLegalMoves"/> entries; or when the book is too large for one
    /// array, in which case <see cref="Open"/> can read it.
    /// </exception>
    /// <exception cref="IOException">Passed through from <paramref name="stream"/>.</exception>
    public static PolyglotBook Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanRead)
        {
            throw new ArgumentException("The stream cannot read.", nameof(stream));
        }

        var bytes = ReadToEnd(stream);
        ThrowIfNotWholeEntries(bytes.Length);
        ThrowIfNotSortedOrOverfull(bytes);
        return new PolyglotBook(bytes);
    }

    /// <summary>
    /// Writes every book entry for a position to the specified span, in the order the book stores them.
    /// </summary>
    /// <param name="position">The position to look up.</param>
    /// <param name="entries">
    /// The span to write the entries to. It needs room for every entry written. <see cref="Move.MaxLegalMoves"/> entries
    /// always suffice for a book from <see cref="Load"/>, and for a book from <see cref="Open"/> unless it stores the same
    /// move for a position more than once.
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

        GC.KeepAlive(this);
        return written;
    }

    /// <summary>
    /// Unmaps the file of a book from <see cref="Open"/>, if it mapped one. A book from <see cref="Load"/> holds nothing
    /// to release, so disposing it is optional. Lookups after this call throw <see cref="ObjectDisposedException"/>,
    /// whichever factory made the book. Do not call while a lookup is running.
    /// </summary>
    public void Dispose()
    {
        _disposed = true;
        _file?.Dispose();
    }

    private static byte[] ReadToEnd(Stream stream)
    {
        if (stream.CanSeek)
        {
            var remaining = Math.Max(0, stream.Length - stream.Position);
            ThrowIfNotWholeEntries(remaining);
            ThrowIfTooLargeToLoad(remaining);
            var bytes = GC.AllocateUninitializedArray<byte>((int)remaining, pinned: true);
            stream.ReadExactly(bytes);
            return bytes;
        }

        using var copy = new MemoryStream();
        var chunk = new byte[CopyChunkSize];
        int read;
        while ((read = stream.Read(chunk)) > 0)
        {
            ThrowIfTooLargeToLoad(copy.Length + read);
            copy.Write(chunk, 0, read);
        }

        var copied = GC.AllocateUninitializedArray<byte>((int)copy.Length, pinned: true);
        copy.GetBuffer().AsSpan(0, copied.Length).CopyTo(copied);
        return copied;
    }

    private static void ThrowIfNotWholeEntries(long length)
    {
        if (length % EntrySize != 0)
        {
            throw new InvalidDataException($"The book's {length} bytes are not a multiple of {EntrySize} bytes, so it is not a Polyglot book.");
        }
    }

    private static void ThrowIfTooLargeToLoad(long length)
    {
        if (length > Array.MaxLength)
        {
            throw new InvalidDataException(
                $"The book is too large to load into one array of at most {Array.MaxLength} bytes. Use PolyglotBook.Open to memory-map it instead.");
        }
    }

    private static void ThrowIfNotSortedOrOverfull(ReadOnlySpan<byte> bytes)
    {
        ulong previousKey = 0;
        var entriesForKey = 0;
        for (var index = 0; index < bytes.Length / EntrySize; index++)
        {
            var key = BinaryPrimitives.ReadUInt64BigEndian(bytes[(index * EntrySize)..]);
            if (key < previousKey)
            {
                throw new InvalidDataException($"The key of entry {index} is less than the key before it, so the book is not sorted.");
            }

            entriesForKey = key == previousKey ? entriesForKey + 1 : 1;
            if (entriesForKey > Move.MaxLegalMoves)
            {
                throw new InvalidDataException($"Key {key:X16} holds more than {Move.MaxLegalMoves} entries, the most legal moves any position has.");
            }

            previousKey = key;
        }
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

    private ReadOnlySpan<byte> EntryAt(long index) => new(_start + index * EntrySize, EntrySize);
}
