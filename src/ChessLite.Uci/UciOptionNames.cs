namespace ChessLite.Uci;

/// <summary>
/// The names of some of the options whose meaning UCI fixes, so a GUI can set them on any engine that declares them.
/// </summary>
public static class UciOptionNames
{
    /// <summary>The check option that tells an engine it may be asked to ponder, so it can budget its time for it.</summary>
    public const string Ponder = "Ponder";

    /// <summary>The spin option that says how many lines an engine reports side by side, best first.</summary>
    public const string MultiPv = "MultiPV";

    /// <summary>The check option that tells an engine it analyses a position instead of playing a game.</summary>
    public const string AnalyseMode = "UCI_AnalyseMode";

    /// <summary>The check option that tells an engine to read and write each castle as the king taking its own rook.</summary>
    public const string Chess960 = "UCI_Chess960";
}
