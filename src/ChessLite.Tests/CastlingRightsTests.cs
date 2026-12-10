using ChessLite.Primitives;

namespace ChessLite.Tests;

public class CastlingRightsTests
{
    internal const CastlingRights AllRights =
        CastlingRights.WhiteKingside | CastlingRights.WhiteQueenside | CastlingRights.BlackKingside | CastlingRights.BlackQueenside;

    [Test]
    [Arguments(AllRights, CastlingRights.WhiteKingside,
        CastlingRights.WhiteQueenside | CastlingRights.BlackKingside | CastlingRights.BlackQueenside)]
    [Arguments(AllRights, CastlingRights.WhiteKingside | CastlingRights.BlackQueenside,
        CastlingRights.WhiteQueenside | CastlingRights.BlackKingside)]
    [Arguments(CastlingRights.WhiteQueenside | CastlingRights.BlackKingside, CastlingRights.WhiteKingside,
        CastlingRights.WhiteQueenside | CastlingRights.BlackKingside)]
    [Arguments(CastlingRights.BlackQueenside, CastlingRights.None, CastlingRights.BlackQueenside)]
    [Arguments(CastlingRights.None, AllRights, CastlingRights.None)]
    public async Task Remove_SomeRights_ClearsOnlyThoseRights(CastlingRights rights, CastlingRights removed, CastlingRights expected)
    {
        await Assert.That(rights.Remove(removed)).IsEqualTo(expected);
    }
}
