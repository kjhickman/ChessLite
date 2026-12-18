using System.Numerics;
using System.Runtime.CompilerServices;

namespace ChessLite;

internal sealed class CastlingLayout
{
    private const int RightCount = 4;
    private const int RightsPerColor = 2;
    private const int SquareCount = 64;
    private const int RightsSubsetCount = 1 << RightCount;
    private const Square StandardWhiteKing = Square.e1;
    private const Square StandardBlackKing = Square.e8;
    internal const CastlingRights WhiteRights = CastlingRights.WhiteKingside | CastlingRights.WhiteQueenside;
    internal const CastlingRights BlackRights = CastlingRights.BlackKingside | CastlingRights.BlackQueenside;
    internal const CastlingRights AllRights = WhiteRights | BlackRights;

    internal static readonly CastlingLayout Standard = new(StandardWhiteKing, StandardBlackKing, StandardRookSquares);

    private readonly CastlePathByRight _castlePaths;
    private readonly RightsBySquare _rightsKept;
    private readonly KeyByRightsSubset _castlingKeys;

    private static ReadOnlySpan<Square> StandardRookSquares => [Square.h1, Square.a1, Square.h8, Square.a8];

    private CastlingLayout(Square whiteKing, Square blackKing, ReadOnlySpan<Square> rookSquares)
    {
        for (var square = 0; square < SquareCount; square++)
        {
            _rightsKept[square] = AllRights;
        }

        _rightsKept[(int)whiteKing] &= ~WhiteRights;
        _rightsKept[(int)blackKing] &= ~BlackRights;
        for (var right = 0; right < RightCount; right++)
        {
            var isWhite = WhiteRights.ContainsAny(FlagOf(right));
            var king = isWhite ? whiteKing : blackKing;
            _castlePaths[right] = new CastlePath(king, rookSquares[right]);
            _rightsKept[(int)rookSquares[right]] &= ~FlagOf(right);
            if (king != (isWhite ? StandardWhiteKing : StandardBlackKing) || rookSquares[right] != StandardRookSquares[right])
            {
                Chess960Rights |= FlagOf(right);
            }
        }

        for (var subset = 0; subset < RightsSubsetCount; subset++)
        {
            var key = Zobrist.GetCastlingKey((CastlingRights)subset);
            for (var right = 0; right < RightCount; right++)
            {
                var rookFile = rookSquares[right].GetFile();
                if (((CastlingRights)subset).ContainsAny(FlagOf(right)) && rookFile != StandardRookSquares[right].GetFile())
                {
                    key ^= Zobrist.GetCastlingRookFileKey(right, rookFile);
                }
            }

            _castlingKeys[subset] = key;
        }
    }

    internal static CastlingLayout Create(in PositionSetup setup)
    {
        var rights = setup.CastlingRights;
        var whiteKing = rights.ContainsAny(WhiteRights) ? setup.Pieces[PlayerColor.White, PieceKind.King].GetFirstSquare() : StandardWhiteKing;
        var blackKing = rights.ContainsAny(BlackRights) ? setup.Pieces[PlayerColor.Black, PieceKind.King].GetFirstSquare() : StandardBlackKing;
        Span<Square> rookSquares =
        [
            setup.WhiteKingsideRook, setup.WhiteQueensideRook, setup.BlackKingsideRook, setup.BlackQueensideRook,
        ];

        var isStandard = whiteKing == StandardWhiteKing && blackKing == StandardBlackKing;
        for (var right = 0; right < RightCount; right++)
        {
            if (!rights.ContainsAny(FlagOf(right)))
            {
                rookSquares[right] = StandardRookSquares[right];
            }

            isStandard &= rookSquares[right] == StandardRookSquares[right];
        }

        return isStandard ? Standard : new CastlingLayout(whiteKing, blackKing, rookSquares);
    }

    internal CastlingRights Chess960Rights { get; }

    internal static Square FindOutermostRook(Bitboard rooks, Square king, bool kingside)
    {
        var corner = SquareExtensions.FromRankFile(king.GetRank(), kingside ? 7 : 0);
        var towardKing = kingside ? -1 : 1;
        for (var square = corner; square != king; square += towardKing)
        {
            if (rooks.Intersects(square))
            {
                return square;
            }
        }

        return corner;
    }

    internal Square GetRookSquare(CastlingRights right) => GetCastlePath(right).RookFrom;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ref readonly CastlePath GetCastlePath(CastlingRights right) =>
        ref _castlePaths[BitOperations.TrailingZeroCount((uint)right)];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal CastlingRights GetRightsKeptByMove(Square from, Square to) =>
        _rightsKept[(int)from] & _rightsKept[(int)to];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ulong GetCastlingKey(CastlingRights rights) => _castlingKeys[(int)rights];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static CastlingRights RightsOf(PlayerColor color) =>
        (CastlingRights)((int)WhiteRights << (RightsPerColor * ((int)color & 1)));

    private static CastlingRights FlagOf(int right) => (CastlingRights)(1 << right);

    [InlineArray(RightCount)]
    private struct CastlePathByRight
    {
        private CastlePath _first;
    }

    [InlineArray(SquareCount)]
    private struct RightsBySquare
    {
        private CastlingRights _first;
    }

    [InlineArray(RightsSubsetCount)]
    private struct KeyByRightsSubset
    {
        private ulong _first;
    }
}
