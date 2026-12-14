using ChessLite.Parsing;
using ChessLite.Primitives;
using ChessLite.State;

namespace ChessLite.Tests;

internal static class Chess960
{
    internal static Square[] Squares(string names)
    {
        return names.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Enum.Parse<Square>).ToArray();
    }

    internal static Position BuildPosition(string fenWithoutCastlingRights, params Square[] castlingRooks)
    {
        var builder = Fen.ParseBuilder(fenWithoutCastlingRights);
        foreach (var rook in castlingRooks)
        {
            var isWhite = rook.GetRank() == 0;
            var king = (isWhite ? builder.WhiteKing : builder.BlackKing).GetFirstSquare();
            var right = (isWhite, rook > king) switch
            {
                (true, true) => CastlingRights.WhiteKingside,
                (true, false) => CastlingRights.WhiteQueenside,
                (false, true) => CastlingRights.BlackKingside,
                (false, false) => CastlingRights.BlackQueenside,
            };
            builder.SetCastlingRights(builder.CastlingRights | right).SetCastlingRook(right, rook);
        }

        return builder.Build();
    }

    internal static (ulong Hash, CastlingRights Rights, string Rooks, string Pieces) StateOf(Position position) =>
        (position.ZobristHash, position.CastlingRights, CastlingRooks(position), string.Join(' ', position.EnumeratePieces()));

    internal static string CastlingRooks(Position position) =>
        $"{position.WhiteKingsideRook} {position.WhiteQueensideRook} {position.BlackKingsideRook} {position.BlackQueensideRook}";
}
