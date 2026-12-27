using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace ChessLite.Uci;

/// <summary>
/// An option an engine declares with <c>option</c>: its name, its kind, its default and the values it takes.
/// </summary>
/// <remarks>
/// The kinds are the sealed records nested here, one for each option type UCI defines. A <see cref="Spin"/> default outside
/// the limits and a <see cref="Combo"/> default that is not among the choices are read as the engine declared them.
/// </remarks>
public abstract record UciOption : UciMessage
{
    private protected UciOption(string name) => Name = name;

    /// <summary>The option's name. It may hold spaces, and is read with one space between its words.</summary>
    public string Name { get; init; }

    /// <summary>
    /// The default as <see cref="UciCommand.SetOption"/> would set it, or <see langword="null"/> for a <see cref="Button"/>.
    /// </summary>
    public abstract string? DefaultText { get; }

    /// <summary>Whether <paramref name="name"/> names this option. UCI compares option names in any case.</summary>
    /// <param name="name">The name to compare.</param>
    /// <returns><see langword="true"/> if it names this option. Otherwise, <see langword="false"/>.</returns>
    public bool Matches(string name) => string.Equals(Name, name, StringComparison.OrdinalIgnoreCase);

    /// <summary>Checks a text a user gave for this option and returns it as <see cref="UciCommand.SetOption"/> sets it.</summary>
    /// <param name="text">The text to check. Text with a line break is refused.</param>
    /// <param name="value">
    /// <c>true</c> or <c>false</c> for a <see cref="Check"/>, a number in invariant digits for a <see cref="Spin"/>, a choice
    /// spelled as the engine declared it for a <see cref="Combo"/>, or the text itself for a <see cref="Text"/>.
    /// <see langword="null"/> when the option does not take <paramref name="text"/>.
    /// </param>
    /// <returns><see langword="true"/> if the option takes the text. Always <see langword="false"/> for a <see cref="Button"/>.</returns>
    /// <remarks>An accepted value is accepted again and comes back unchanged.</remarks>
    public bool TryAccept(string text, [NotNullWhen(true)] out string? value)
    {
        value = text == text.ReplaceLineEndings(" ") ? Accept(text) : null;
        return value is not null;
    }

    private protected abstract string? Accept(string text);

    private LineWriter Declaration(string type) => new LineWriter("option").Field("name", Name).Field("type", type);

    internal static UciOption? Read(LineReader words)
    {
        if (words.Next() is not "name")
        {
            return null;
        }

        var name = words.TextUntil(static word => word is "type");
        words.Next();
        var type = words.Next();
        if (name is "")
        {
            return null;
        }

        if (type is "string")
        {
            var text = words.Next() is "default" ? words.Rest.ToString() : "";
            return new Text(name, text is LineWriter.EmptyText ? "" : text);
        }

        string? @default = null;
        long? min = null, max = null;
        var choices = new List<string>();
        while (!words.IsAtEnd)
        {
            switch (words.Next())
            {
                case "default":
                    @default = words.TextUntil(IsField);
                    break;
                case "min":
                    min = words.Number() ?? min;
                    break;
                case "max":
                    max = words.Number() ?? max;
                    break;
                case "var":
                    choices.Add(words.TextUntil(IsField));
                    break;
            }
        }

        return type switch
        {
            "check" when bool.TryParse(@default, out var isOn) => new Check(name, isOn),
            "spin" when new LineReader(@default).Number() is { } value && min is { } low && max is { } high =>
                new Spin(name, value, low, high),
            "combo" when @default is not null && choices.Count > 0 => new Combo(name, @default, choices),
            "button" => new Button(name),
            _ => null,
        };
    }

    private static bool IsField(ReadOnlySpan<char> word) => word is "default" or "min" or "max" or "var";

    /// <summary><c>check</c>: on or off.</summary>
    /// <param name="Name">The option's name.</param>
    /// <param name="Default">Whether it starts on.</param>
    public sealed record Check(string Name, bool Default) : UciOption(Name)
    {
        /// <inheritdoc/>
        public override string DefaultText => TextOf(Default);

        private protected override string? Accept(string text) => bool.TryParse(text, out var isOn) ? TextOf(isOn) : null;

        private static string TextOf(bool isOn) => isOn ? "true" : "false";

        private protected override string Write() => Declaration("check").Field("default", DefaultText).ToString();
    }

    /// <summary><c>spin</c>: a whole number within limits.</summary>
    /// <param name="Name">The option's name.</param>
    /// <param name="Default">The value it starts with.</param>
    /// <param name="Min">The least value it takes.</param>
    /// <param name="Max">The greatest value it takes.</param>
    public sealed record Spin(string Name, long Default, long Min, long Max) : UciOption(Name)
    {
        /// <inheritdoc/>
        public override string DefaultText => Default.ToString(CultureInfo.InvariantCulture);

        /// <summary>Moves a number inside the limits.</summary>
        /// <param name="value">Any number.</param>
        /// <returns>
        /// The value nearest to <paramref name="value"/> from <see cref="Min"/> to <see cref="Max"/>, or <see cref="Min"/> when
        /// the limits are the wrong way round.
        /// </returns>
        public long Clamp(long value) => Math.Max(Min, Math.Min(value, Max));

        private protected override string? Accept(string text) =>
            long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) && number >= Min && number <= Max
                ? number.ToString(CultureInfo.InvariantCulture)
                : null;

        private protected override string Write() =>
            Declaration("spin").Field("default", Default).Field("min", Min).Field("max", Max).ToString();
    }

    /// <summary><c>combo</c>: one of a list of choices.</summary>
    /// <param name="Name">The option's name.</param>
    /// <param name="Default">The choice it starts with. An engine may declare one that is not among <paramref name="Choices"/>.</param>
    /// <param name="Choices">The choices, in the order the engine declared them.</param>
    /// <remarks>The default and the choices are read with one space between their words.</remarks>
    public sealed record Combo(string Name, string Default, IReadOnlyList<string> Choices) : UciOption(Name)
    {
        /// <inheritdoc/>
        public override string DefaultText => Default;

        private protected override string? Accept(string text) =>
            Choices.FirstOrDefault(choice => string.Equals(choice, text, StringComparison.OrdinalIgnoreCase));

        private protected override string Write()
        {
            var line = Declaration("combo").Field("default", Default);
            foreach (var choice in Choices)
            {
                line.Field("var", choice);
            }

            return line.ToString();
        }
    }

    /// <summary><c>string</c>: any text on one line.</summary>
    /// <param name="Name">The option's name.</param>
    /// <param name="Default">
    /// The text it starts with. The empty string is written as <c>&lt;empty&gt;</c>, and <c>&lt;empty&gt;</c> is read as the
    /// empty string.
    /// </param>
    public sealed record Text(string Name, string Default) : UciOption(Name)
    {
        /// <inheritdoc/>
        public override string DefaultText => Default;

        private protected override string? Accept(string text) => text;

        private protected override string Write() =>
            Declaration("string").Field("default", Default is "" ? LineWriter.EmptyText : Default).ToString();
    }

    /// <summary><c>button</c>: an action with no value.</summary>
    /// <param name="Name">The option's name.</param>
    public sealed record Button(string Name) : UciOption(Name)
    {
        /// <inheritdoc/>
        public override string? DefaultText => null;

        private protected override string? Accept(string text) => null;

        private protected override string Write() => Declaration("button").ToString();
    }
}
