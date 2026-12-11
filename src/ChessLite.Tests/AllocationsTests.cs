namespace ChessLite.Tests;

public class AllocationsTests
{
    [Test]
    public async Task FewestBytesPerRun_ActionThatAllocatesEveryCall_ReportsTheAllocation()
    {
        byte[]? kept = null;

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1, () => kept = new byte[64]);

        await Assert.That(allocated).IsGreaterThanOrEqualTo(64);
        await Assert.That(kept).IsNotNull();
    }

    [Test]
    public async Task FewestBytesPerRun_ActionThatAllocatesOnEveryTenthCall_ReportsTheAllocation()
    {
        byte[]? kept = null;
        var calls = 0;

        var allocated = Allocations.FewestBytesPerRun(callsPerRun: 1_000, () =>
        {
            if (calls++ % 10 == 0)
            {
                kept = new byte[64];
            }
        });

        await Assert.That(allocated).IsGreaterThanOrEqualTo(100 * 64);
        await Assert.That(kept).IsNotNull();
    }

    [Test]
    public async Task FewestBytesPerRun_ActionThatAllocatesInSomeRuns_ReportsZero()
    {
        const int callsPerRun = 10;
        byte[]? kept = null;
        var calls = 0;

        var allocated = Allocations.FewestBytesPerRun(callsPerRun, () =>
        {
            if (calls++ / callsPerRun % 2 == 0)
            {
                kept = new byte[64];
            }
        });

        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(kept).IsNotNull();
    }
}
