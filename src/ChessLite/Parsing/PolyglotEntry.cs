namespace ChessLite.Parsing;

/// <summary>
/// Describes one entry of a Polyglot opening book, read by <see cref="PolyglotBook.WriteEntries"/>.
/// </summary>
/// <param name="Move">The legal move the entry names in the position it was read for.</param>
/// <param name="Weight">
/// The weight of the move as the book stores it. Books usually make it proportional to how good or how often played
/// the move is, so a move's chance of being chosen is its weight divided by the sum of all weights for the position.
/// </param>
/// <param name="Learn">The learn field as the book stores it. Most books leave it zero.</param>
public readonly record struct PolyglotEntry(Move Move, ushort Weight, uint Learn);
