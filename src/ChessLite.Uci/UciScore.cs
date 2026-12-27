namespace ChessLite.Uci;

/// <summary>
/// An evaluation as UCI sends it, in centipawns or in moves to mate. An engine reports it from the point of view of the
/// side to move.
/// </summary>
/// <remarks>The default value is zero centipawns, exact.</remarks>
public readonly record struct UciScore
{
    private UciScore(int value, bool isMate, UciBound bound)
    {
        Value = Math.Max(value, -int.MaxValue);
        IsMate = isMate;
        Bound = bound;
    }

    /// <summary>
    /// Centipawns, or moves to mate when <see cref="IsMate"/> is <see langword="true"/>. Never <see cref="int.MinValue"/>,
    /// so it can always be negated.
    /// </summary>
    public int Value { get; }

    /// <summary>Whether <see cref="Value"/> counts moves to mate instead of centipawns.</summary>
    public bool IsMate { get; }

    /// <summary>Whether the true evaluation is this one, at least this, or at most this.</summary>
    public UciBound Bound { get; }

    /// <summary>Creates an evaluation in centipawns.</summary>
    /// <param name="value">
    /// The centipawns. A positive number favors the side whose point of view this is. <see cref="int.MinValue"/> becomes the
    /// number above it.
    /// </param>
    /// <param name="bound">How the true evaluation relates to this one.</param>
    /// <returns>The evaluation.</returns>
    public static UciScore Centipawns(int value, UciBound bound = UciBound.Exact) => new(value, isMate: false, bound);

    /// <summary>Creates an evaluation that announces mate.</summary>
    /// <param name="moves">
    /// The moves to mate, not plies. A negative number is a mate against the side whose point of view this is.
    /// <see cref="int.MinValue"/> becomes the number above it.
    /// </param>
    /// <param name="bound">How the true evaluation relates to this one.</param>
    /// <returns>The evaluation.</returns>
    public static UciScore MateIn(int moves, UciBound bound = UciBound.Exact) => new(moves, isMate: true, bound);

    /// <summary>Converts an evaluation an engine reported to White's point of view.</summary>
    /// <param name="engine">The side the engine searched for, whose point of view this evaluation has.</param>
    /// <returns>
    /// This evaluation for <see cref="PlayerColor.White"/>. For <see cref="PlayerColor.Black"/>, the value is negated, a lower
    /// bound becomes an upper bound, and an upper bound becomes a lower one.
    /// </returns>
    public UciScore ForWhite(PlayerColor engine) => engine == PlayerColor.White
        ? this
        : new UciScore(-Value, IsMate, Bound switch
        {
            UciBound.Lower => UciBound.Upper,
            UciBound.Upper => UciBound.Lower,
            _ => UciBound.Exact,
        });
}

/// <summary>How the true evaluation relates to a <see cref="UciScore"/>.</summary>
public enum UciBound : byte
{
    /// <summary>The true evaluation is this one.</summary>
    Exact,

    /// <summary>The true evaluation is at least this, sent as <c>lowerbound</c>.</summary>
    Lower,

    /// <summary>The true evaluation is at most this, sent as <c>upperbound</c>.</summary>
    Upper,
}
