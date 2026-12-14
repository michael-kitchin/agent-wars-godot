using AgentWars.Core.Briefings.Mercenaries;

namespace AgentWars.Core.Tests.Briefings.Mercenaries;

/// <summary>Checks the treasury projection with numbers worked out by hand.</summary>
/// <remarks>
/// <para>Purpose: The exported situations rarely reach the edges of the projection, so these cases pin them.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Each projection gives the turns and the queued credits that the reference's loop gives.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TreasuryForecastTests
{
    [Fact]
    public void WithoutQueuesTheTreasuryCoversItsOwnShareOfUpkeep()
    {
        (int? cover, int queued) = TreasuryForecast.Project(100, 30, [], 10, 10, 100);
        Assert.Equal(3, cover);
        Assert.Equal(0, queued);
    }

    [Fact]
    public void WithoutUpkeepThereIsNoCoverFigure()
    {
        (int? cover, int queued) = TreasuryForecast.Project(5, 0, [new CreditsQueueRow(3, 0, 5)], 10, 10, 100);
        Assert.Null(cover);
        Assert.Equal(30, queued);
    }

    [Fact]
    public void ACityThatMakesNothingPaysOnlyWhatItAlreadyStored()
    {
        (int? cover, int queued) = TreasuryForecast.Project(0, 10, [new CreditsQueueRow(5, 25, 0)], 10, 10, 100);
        Assert.Equal(2, cover);
        Assert.Equal(20, queued);
    }

    [Fact]
    public void AQueueThatPaysEveryTurnKeepsTheTreasuryAliveThroughTheHorizon()
    {
        (int? cover, _) = TreasuryForecast.Project(10, 10, [new CreditsQueueRow(1000, 0, 10)], 10, 10, 100);
        Assert.Null(cover);
    }
}
