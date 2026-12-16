using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the band where symbols stand raised.</summary>
/// <remarks>
/// <para>Purpose: The band turns on at 44 px and off below 36 px, and holds between.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SymbolDetailTests
{
    /// <summary>The ends of the band.</summary>
    /// <remarks>
    /// <para>Purpose: On at the near end, off at the far end, whatever the state was.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: As described.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheEndsDoNotDependOnTheState()
    {
        Assert.True(SymbolDetail.Raised(false, 44.0));
        Assert.True(SymbolDetail.Raised(true, 100.0));
        Assert.False(SymbolDetail.Raised(true, 35.9));
        Assert.False(SymbolDetail.Raised(false, 10.0));
    }

    /// <summary>The hysteresis holds both ways.</summary>
    /// <remarks>
    /// <para>Purpose: Between 36 and 44 px the state stays as it was.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The old state in between.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BetweenTheLimitsTheStateStays()
    {
        Assert.True(SymbolDetail.Raised(true, 40.0));
        Assert.False(SymbolDetail.Raised(false, 40.0));
        Assert.True(SymbolDetail.Raised(true, 36.0));
        Assert.False(SymbolDetail.Raised(false, 43.9));
    }
}
