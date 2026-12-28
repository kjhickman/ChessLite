using System.Globalization;
using System.Text;

namespace ChessLite.Uci;

internal readonly struct LineWriter(string start)
{
    public const string EmptyText = "<empty>";

    private const int UsualLength = 128;

    private readonly StringBuilder _line = new(start, UsualLength);

    public LineWriter Word(ReadOnlySpan<char> word)
    {
        _line.Append(' ').Append(word);
        return this;
    }

    public LineWriter Flag(string name, bool isSet) => isSet ? Word(name) : this;

    public LineWriter Field(string name, string? value) => value is null ? this : Word(name).Word(value);

    public LineWriter Field(string name, long? value)
    {
        if (value is { } number)
        {
            _line.Append(CultureInfo.InvariantCulture, $" {name} {number}");
        }

        return this;
    }

    public LineWriter Field(string name, IReadOnlyList<string> words)
    {
        if (words.Count > 0)
        {
            _line.Append(' ').Append(name).Append(' ').AppendJoin(' ', words);
        }

        return this;
    }

    public override string ToString() => _line.ToString();
}
