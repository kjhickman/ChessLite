using ChessLite.Movement;

namespace ChessLite.Syzygy;

/// <summary>
/// Describes one legal root move ranked by <see cref="SyzygyTablebases.TryProbeRoot"/>.
/// </summary>
/// <remarks>
/// A higher <see cref="Rank"/> is better for the side to move at the root, and moves that share the highest rank
/// all keep the best result the tables allow. Wins that reach a zeroing move within the fifty-move rule share
/// the top rank. Wins that need longer, or that follow a repetition, rank lower the more plies they need.
/// Draws rank zero. Losses that reach a zeroing move within the fifty-move rule share the bottom rank, and longer
/// losses rank higher the more plies they need.
/// </remarks>
/// <param name="Move">The legal move.</param>
/// <param name="Wdl">The result of the move for the side to move at the root, classified from <paramref name="Rank"/>.</param>
/// <param name="Dtz">
/// The distance to zeroing in plies from the root position when this move is played, counting the move itself, from the
/// root side's perspective. It is positive when the move wins, negative when it loses, and zero for a draw, so a winning
/// capture, pawn move, or mate is 1. A cursed win or blessed loss adds 100 to the magnitude. <see langword="null"/>
/// when the moves were ranked by WDL tables only.
/// </param>
/// <param name="Rank">The tablebase rank of the move. Higher is better for the side to move at the root.</param>
public readonly record struct SyzygyRootMove(Move Move, SyzygyWdl Wdl, int? Dtz, int Rank);

/// <summary>
/// Specifies which tables ranked the root moves in <see cref="SyzygyTablebases.TryProbeRoot"/>.
/// </summary>
public enum SyzygyRootTables
{
    /// <summary>No moves were ranked. No table covers the position, it has no legal moves, or a needed table is missing or unreadable.</summary>
    None,

    /// <summary>The moves were ranked by WDL tables because a DTZ table was missing or unreadable.</summary>
    Wdl,

    /// <summary>The moves were ranked by DTZ tables.</summary>
    Dtz,
}
