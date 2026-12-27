namespace ChessLite.Uci.Tests;

public class UciScoreTests
{
    [Test]
    public async Task ForWhite_WhiteEngine_KeepsTheScore()
    {
        var score = UciScore.Centipawns(31, UciBound.Lower);

        await Assert.That(score.ForWhite(PlayerColor.White)).IsEqualTo(score);
    }

    [Test]
    [Arguments(UciBound.Exact, UciBound.Exact)]
    [Arguments(UciBound.Lower, UciBound.Upper)]
    [Arguments(UciBound.Upper, UciBound.Lower)]
    public async Task ForWhite_BlackEngine_NegatesTheValueAndSwapsTheBound(UciBound bound, UciBound expected)
    {
        await Assert.That(UciScore.Centipawns(31, bound).ForWhite(PlayerColor.Black)).IsEqualTo(UciScore.Centipawns(-31, expected));
        await Assert.That(UciScore.MateIn(-3, bound).ForWhite(PlayerColor.Black)).IsEqualTo(UciScore.MateIn(3, expected));
    }

    [Test]
    public async Task ForWhite_LeastValue_CanBeNegated()
    {
        await Assert.That(UciScore.Centipawns(int.MinValue).ForWhite(PlayerColor.Black).Value).IsEqualTo(int.MaxValue);
        await Assert.That(UciScore.MateIn(int.MinValue).ForWhite(PlayerColor.Black).Value).IsEqualTo(int.MaxValue);
    }

    [Test]
    public async Task Default_Score_IsZeroCentipawnsExact()
    {
        await Assert.That(default(UciScore)).IsEqualTo(UciScore.Centipawns(0, UciBound.Exact));
    }
}
