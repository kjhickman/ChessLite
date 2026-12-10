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
        var setup = Fen.ParseSetup(fenWithoutCastlingRights);
        foreach (var rook in castlingRooks)
        {
            var isWhite = rook.GetRank() == 0;
            var king = (isWhite ? setup.WhiteKing : setup.BlackKing).GetFirstSquare();
            switch (isWhite, rook > king)
            {
                case (true, true):
                    setup.WhiteKingsideRook = rook;
                    setup.CastlingRights |= CastlingRights.WhiteKingside;
                    break;
                case (true, false):
                    setup.WhiteQueensideRook = rook;
                    setup.CastlingRights |= CastlingRights.WhiteQueenside;
                    break;
                case (false, true):
                    setup.BlackKingsideRook = rook;
                    setup.CastlingRights |= CastlingRights.BlackKingside;
                    break;
                case (false, false):
                    setup.BlackQueensideRook = rook;
                    setup.CastlingRights |= CastlingRights.BlackQueenside;
                    break;
            }
        }

        return setup.Build();
    }

    internal static (ulong Hash, CastlingRights Rights, string Rooks, string Pieces) StateOf(Position position) =>
        (position.ZobristHash, position.CastlingRights, CastlingRooks(position), string.Join(' ', position.EnumeratePieces()));

    internal static string CastlingRooks(Position position) =>
        $"{position.WhiteKingsideRook} {position.WhiteQueensideRook} {position.BlackKingsideRook} {position.BlackQueensideRook}";
}
