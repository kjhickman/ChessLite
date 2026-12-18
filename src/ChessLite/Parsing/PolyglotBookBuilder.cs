using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace ChessLite.Parsing;

/// <summary>
/// Collects weighted moves by position and writes them as a Polyglot opening book (<c>.bin</c>).
/// </summary>
/// <remarks>
/// <para>
/// Adding the same move for the same key again adds its weight to the move's total. Positions that differ only in what
/// <see cref="Polyglot.Key"/> ignores, such as move counters or an en passant target no pawn stands beside, share
/// entries, so transpositions merge.
/// </para>
/// <para>
/// Not thread-safe. <see cref="WriteTo"/> does not consume the builder, so it can write any number of times and keep
/// adding in between.
/// </para>
/// </remarks>
public sealed class PolyglotBookBuilder
{
    private const int EntrySize = Polyglot.EntrySize;
    private const int EntriesPerWrite = 4096;

    private readonly Dictionary<(ulong Key, ushort Move), long> _totals = [];

    /// <summary>
    /// Adds <paramref name="weight"/> to the weight of <paramref name="move"/> in <paramref name="position"/>.
    /// </summary>
    /// <param name="position">The position the move is played from.</param>
    /// <param name="move">A legal move of <paramref name="position"/>.</param>
    /// <param name="weight">
    /// How much to add, at least 0. Totals have no 16-bit limit here; <see cref="WriteTo"/> fits them. A move whose
    /// total is 0 is written with weight 0, which conventionally means "never pick". <see cref="PolyglotBook.WriteEntries"/>
    /// still returns such entries and leaves choosing to the caller.
    /// </param>
    /// <returns>This builder, so calls can be chained.</returns>
    /// <remarks>Does not allocate unless the move is new to the position's key.</remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="position"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="weight"/> is negative.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="move"/> is not a legal move of <paramref name="position"/>.</exception>
    /// <exception cref="OverflowException">Thrown when the move's total weight would pass <see cref="long.MaxValue"/>.</exception>
    public PolyglotBookBuilder Add(Position position, Move move, int weight = 1)
    {
        ArgumentNullException.ThrowIfNull(position);
        ArgumentOutOfRangeException.ThrowIfNegative(weight);
        var bookMove = Polyglot.EncodeMove(move);
        if (!Polyglot.TryDecodeMove(position, bookMove, out var legal) || legal != move)
        {
            throw new ArgumentException($"{Uci.Format(move, chess960: true)} is not a legal move in {Fen.Format(position)}.", nameof(move));
        }

        checked
        {
            CollectionsMarshal.GetValueRefOrAddDefault(_totals, (Polyglot.Key(position), bookMove), out _) += weight;
        }

        return this;
    }

    /// <summary>
    /// Writes the book to <paramref name="destination"/>, one 16-byte entry per distinct key and move, with learn 0.
    /// </summary>
    /// <param name="destination">
    /// The stream to write to, at its current position. It is not flushed, closed, or disposed.
    /// </param>
    /// <remarks>
    /// <para>
    /// Entries go by key, then by written weight from heaviest, then by move code. The first entry of each position
    /// therefore has its heaviest written weight, and the bytes depend only on what was added, never on the order it was added in.
    /// </para>
    /// <para>
    /// A position whose heaviest total passes 65,535 has every total scaled by 65,535 divided by that heaviest total,
    /// rounded down, and a positive total never written below 1. Other positions keep their totals exactly.
    /// </para>
    /// <para>
    /// <see cref="PolyglotBook.Load"/> accepts the result, and each entry decodes by <see cref="Polyglot.TryDecodeMove"/>
    /// in the position it was added for to the move that was added.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="destination"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="destination"/> cannot write.</exception>
    /// <exception cref="IOException">Passed through from <paramref name="destination"/>.</exception>
    public void WriteTo(Stream destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        if (!destination.CanWrite)
        {
            throw new ArgumentException("The stream cannot write.", nameof(destination));
        }

        var entries = FittedEntries();
        Array.Sort(entries);
        var buffer = new byte[EntrySize * Math.Min(entries.Length, EntriesPerWrite)];
        for (var first = 0; first < entries.Length; first += EntriesPerWrite)
        {
            var chunk = entries.AsSpan(first, Math.Min(EntriesPerWrite, entries.Length - first));
            for (var index = 0; index < chunk.Length; index++)
            {
                chunk[index].WriteTo(buffer.AsSpan(EntrySize * index, EntrySize));
            }

            destination.Write(buffer, 0, EntrySize * chunk.Length);
        }
    }

    private BookEntry[] FittedEntries()
    {
        var heaviest = new Dictionary<ulong, long>();
        foreach (var ((key, _), total) in _totals)
        {
            ref var heaviestTotal = ref CollectionsMarshal.GetValueRefOrAddDefault(heaviest, key, out _);
            heaviestTotal = Math.Max(heaviestTotal, total);
        }

        var entries = new BookEntry[_totals.Count];
        var written = 0;
        foreach (var ((key, move), total) in _totals)
        {
            entries[written++] = new BookEntry(key, move, FitWeight(total, heaviest[key]));
        }

        return entries;
    }

    private static ushort FitWeight(long total, long heaviest)
    {
        if (heaviest <= ushort.MaxValue)
        {
            return (ushort)total;
        }

        return total == 0 ? (ushort)0 : (ushort)Math.Max(1, (long)((Int128)total * ushort.MaxValue / heaviest));
    }

    private readonly record struct BookEntry(ulong Key, ushort Move, ushort Weight) : IComparable<BookEntry>
    {
        public int CompareTo(BookEntry other)
        {
            var byKey = Key.CompareTo(other.Key);
            if (byKey != 0)
            {
                return byKey;
            }

            var byWeightDescending = other.Weight.CompareTo(Weight);
            return byWeightDescending != 0 ? byWeightDescending : Move.CompareTo(other.Move);
        }

        public void WriteTo(Span<byte> entry)
        {
            BinaryPrimitives.WriteUInt64BigEndian(entry, Key);
            BinaryPrimitives.WriteUInt16BigEndian(entry[8..], Move);
            BinaryPrimitives.WriteUInt16BigEndian(entry[10..], Weight);
            BinaryPrimitives.WriteUInt32BigEndian(entry[12..], 0);
        }
    }
}
