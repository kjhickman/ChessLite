namespace ChessLite.Syzygy;

/// <summary>
/// Specifies a Syzygy win/draw/loss result from the perspective of the side to move.
/// </summary>
public enum SyzygyWdl
{
    /// <summary>The side to move loses, even with the fifty-move rule.</summary>
    Loss = -2,

    /// <summary>The side to move loses with best play, but the fifty-move rule saves a draw.</summary>
    BlessedLoss = -1,

    /// <summary>The position is a draw with best play.</summary>
    Draw = 0,

    /// <summary>The side to move wins with best play, but the fifty-move rule turns it into a draw.</summary>
    CursedWin = 1,

    /// <summary>The side to move wins, even with the fifty-move rule.</summary>
    Win = 2,
}
