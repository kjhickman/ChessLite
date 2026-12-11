namespace ChessLite.Tests;

public class AllocationsTests
{
    [Test]
    public async Task FewestBytesPerRun_ActionThatAllocatesEveryRun_ReportsTheAllocation()
    {
        byte[]? kept = null;

        var allocated = Allocations.FewestBytesPerRun(() => kept = new byte[64]);

        await Assert.That(allocated).IsGreaterThanOrEqualTo(64);
        await Assert.That(kept).IsNotNull();
    }

    [Test]
    public async Task FewestBytesPerRun_ActionThatAllocatesInSomeRuns_ReportsZero()
    {
        byte[]? kept = null;
        var runs = 0;

        var allocated = Allocations.FewestBytesPerRun(() =>
        {
            if (runs++ % 2 == 0)
            {
                kept = new byte[64];
            }
        });

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(kept).IsNotNull();
    }
}
