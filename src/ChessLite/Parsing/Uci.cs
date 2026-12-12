using ChessLite.Movement;
using ChessLite.Primitives;

namespace ChessLite.Parsing;

/// <summary>
/// Provides methods to format moves in Universal Chess Interface (UCI) notation.
/// </summary>
public static class Uci
{
    private const int MaxLength = 5;

    /// <summary>
    /// Formats a move in UCI notation, in standard or Chess960 form.
    /// </summary>
    /// <param name="move">The move to format.</param>
    /// <param name="chess960">
    /// <see langword="true"/> to write a castle as its king's square followed by its castling rook's square,
    /// as engines do when the <c>UCI_Chess960</c> option is on, for example <c>e1h1</c> for an orthodox kingside castle
    /// and <c>b1a1</c> for a king on b1 castling with the rook on a1.
    /// <see langword="false"/> to write a castle as its king's square followed by the king's destination, for example
    /// <c>e1g1</c>, as <see cref="Move.ToString"/> does.
    /// </param>
    /// <returns>
    /// The UCI text for <paramref name="move"/>. Every move other than a castle is written the same in both forms,
    /// for example <c>e2e4</c> or <c>e7e8q</c>. A null move is written as <c>0000</c>.
    /// </returns>
    public static string Format(Move move, bool chess960)
    {
        if (move == Move.NullMove)
        {
            return "0000";
        }

        var to = chess960 && move.SpecialMoveType is (SpecialMoveType.ShortCastle or SpecialMoveType.LongCastle)
            ? move.GetCastlingRookSquares().From
            : move.To;
        Span<char> uci = stackalloc char[MaxLength];
        var length = Notation.WriteSquare(move.From, uci);
        length += Notation.WriteSquare(to, uci[length..]);
        if (move.PromotedPieceType != PromotedPieceType.None)
        {
            uci[length++] = Notation.GetPromotionLetter(move.PromotedPieceType, lowercase: true);
        }

        return new string(uci[..length]);
    }
}
