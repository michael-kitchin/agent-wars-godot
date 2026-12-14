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
    [Fact]
    public void ALightlyHeldHomeWithinMarchFitsOverlandAndBlitz()
    {
        Assert.Equal([Posture.Overland, Posture.Blitz], PostureFit.FitsFor(new PostureFitFacts(3, 4, false, 3, 0)));
        Assert.Equal([Posture.Overland], PostureFit.FitsFor(new PostureFitFacts(3, 4, false, 4, 0)));
    }

    [Fact]
    public void AHomeOnlyReachableBySeaFitsMaritimeWhenTheLiftCanLandEnough()
    {
        Assert.Equal([Posture.Maritime], PostureFit.FitsFor(new PostureFitFacts(null, 4, true, 0, 8)));
        Assert.Equal([Posture.Strangle, Posture.Maritime], PostureFit.FitsFor(new PostureFitFacts(null, 4, true, 6, 1)));
    }

    [Fact]
    public void AHomeThatCannotBeReachedFitsStrangle()
    {
        Assert.Equal([Posture.Strangle], PostureFit.FitsFor(new PostureFitFacts(null, 4, false, 0, 0)));
        Assert.Equal([Posture.Overland], PostureFit.FitsFor(new PostureFitFacts(20, 4, false, 0, 0)));
    }

    [Fact]
    public void TheStrangleThenMaritimeWordingNamesTheShortfall()
    {
        Assert.Equal("strangle, then maritime", PostureFit.FitsText([Posture.Strangle, Posture.Maritime]));
    }
}
