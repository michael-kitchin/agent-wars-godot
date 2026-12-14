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
    /// <summary>With no credits queues, a treasury of 100 against an upkeep of 30 lasts three turns.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the projection when nothing adds credits, so only the treasury pays.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A cover of three turns and no queued credits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutQueuesTheTreasuryCoversItsOwnShareOfUpkeep()
    {
        (int? cover, int queued) = TreasuryForecast.Project(100, 30, [], 10, 10, 100);
        Assert.Equal(3, cover);
        Assert.Equal(0, queued);
    }

    /// <summary>A seat with no upkeep gets no cover figure but still reports its queued credits.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the early return for a seat that pays nothing, where the treasury cannot run out.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No cover, and 30 queued credits from three items at 10 credits each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutUpkeepThereIsNoCoverFigure()
    {
        (int? cover, int queued) = TreasuryForecast.Project(5, 0, [new CreditsQueueRow(3, 0, 5)], 10, 10, 100);
        Assert.Null(cover);
        Assert.Equal(30, queued);
    }

    /// <summary>A queue that makes no new points pays out only the items its stored points can buy.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the rule that a queue with zero points each turn counts only the items its stored points can already pay for.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Two items are queued for 20 credits, and the treasury of 0 plus those 20 covers two turns of upkeep.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACityThatMakesNothingPaysOnlyWhatItAlreadyStored()
    {
        (int? cover, int queued) = TreasuryForecast.Project(0, 10, [new CreditsQueueRow(5, 25, 0)], 10, 10, 100);
        Assert.Equal(2, cover);
        Assert.Equal(20, queued);
    }

    /// <summary>A queue that pays as much as the upkeep each turn never lets the treasury run out.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the end of the loop, where the horizon passes without a shortfall.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No cover figure, because 10 points each turn buy one 10-credit item against an upkeep of 10 for all 100 turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AQueueThatPaysEveryTurnKeepsTheTreasuryAliveThroughTheHorizon()
    {
        (int? cover, _) = TreasuryForecast.Project(10, 10, [new CreditsQueueRow(1000, 0, 10)], 10, 10, 100);
        Assert.Null(cover);
    }
}
