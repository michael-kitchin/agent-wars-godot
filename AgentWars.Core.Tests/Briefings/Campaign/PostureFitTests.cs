using AgentWars.Core.Briefings.Campaign;
using AgentWars.Core.Campaigns;

namespace AgentWars.Core.Tests.Briefings.Campaign;

/// <summary>Checks which postures fit an enemy home in the edge cases.</summary>
/// <remarks>
/// <para>Purpose: The exported situations rarely reach every branch of the fit rules, so these cases pin them.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Each set of facts gives the postures of the reference's rules.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PostureFitTests
{
    /// <summary>A home within the march limit fits blitz only while its garrison is at most three.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the land branch of the fit rules at the light-garrison edge.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Three steps and a garrison of 3 give overland and blitz, and a garrison of 4 gives overland alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALightlyHeldHomeWithinMarchFitsOverlandAndBlitz()
    {
        Assert.Equal([Posture.Overland, Posture.Blitz], PostureFit.FitsFor(new PostureFitFacts(3, 4, false, 3, 0)));
        Assert.Equal([Posture.Overland], PostureFit.FitsFor(new PostureFitFacts(3, 4, false, 4, 0)));
    }

    /// <summary>A home with no land route but a sea landing fits maritime, and strangle first when the lift is too small.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the sea branch of the fit rules at the point where the lift capacity covers the landing the garrison needs.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A garrison of 0 with room for 8 gives maritime alone. A garrison of 6 with room for 1 gives strangle, then maritime.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHomeOnlyReachableBySeaFitsMaritimeWhenTheLiftCanLandEnough()
    {
        Assert.Equal([Posture.Maritime], PostureFit.FitsFor(new PostureFitFacts(null, 4, true, 0, 8)));
        Assert.Equal([Posture.Strangle, Posture.Maritime], PostureFit.FitsFor(new PostureFitFacts(null, 4, true, 6, 1)));
    }

    /// <summary>A home with no sea landing fits strangle without a land route and overland with a distant one.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the last branch of the fit rules, where neither a short march nor a landing is possible.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: No land steps give strangle. Twenty land steps, beyond the march limit, still give overland.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHomeThatCannotBeReachedFitsStrangle()
    {
        Assert.Equal([Posture.Strangle], PostureFit.FitsFor(new PostureFitFacts(null, 4, false, 0, 0)));
        Assert.Equal([Posture.Overland], PostureFit.FitsFor(new PostureFitFacts(20, 4, false, 0, 0)));
    }

    /// <summary>Strangle followed by maritime is written as one short phrase.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the special wording that the fit line and the attention bullet use for the two-posture case.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The phrase "strangle, then maritime".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStrangleThenMaritimeWordingNamesTheShortfall()
    {
        Assert.Equal("strangle, then maritime", PostureFit.FitsText([Posture.Strangle, Posture.Maritime]));
    }
}
