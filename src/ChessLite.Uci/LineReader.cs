using System.Globalization;

namespace ChessLite.Uci;

internal ref struct LineReader(ReadOnlySpan<char> line)
{
    private const long MaxMilliseconds = long.MaxValue / TimeSpan.TicksPerMillisecond;

    public ReadOnlySpan<char> Rest { get; private set; } = line.Trim();

    public readonly bool IsAtEnd => Rest.IsEmpty;

    public readonly ReadOnlySpan<char> Peek()
    {
        var length = 0;
        while (length < Rest.Length && !char.IsWhiteSpace(Rest[length]))
        {
            length++;
        }

        return Rest[..length];
    }

    public ReadOnlySpan<char> Next()
    {
        var word = Peek();
        Rest = Rest[word.Length..].TrimStart();
        return word;
    }

    public string[] Next(int count)
    {
        string[] words = count == 0 ? [] : new string[count];
        for (var i = 0; i < count; i++)
        {
            words[i] = Next().ToString();
        }

        return words;
    }

    public string TextUntil(Func<ReadOnlySpan<char>, bool> isEnd)
    {
        var words = new List<string>();
        while (!IsAtEnd && !isEnd(Peek()))
        {
            words.Add(Next().ToString());
        }

        return string.Join(' ', words);
    }

    public long? Number(long min = long.MinValue, long max = long.MaxValue)
    {
        if (!long.TryParse(Peek(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            || number < min
            || number > max)
        {
            return null;
        }

        Next();
        return number;
    }

    public int? Int(int min = int.MinValue) => (int?)Number(min, int.MaxValue);

    public TimeSpan? Milliseconds() =>
        Number(-MaxMilliseconds, MaxMilliseconds) is { } milliseconds ? TimeSpan.FromMilliseconds(milliseconds) : null;
}
