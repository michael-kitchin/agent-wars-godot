using AgentWars.Core.Movement;

namespace AgentWars.Core.Tests.Movement;

/// <summary>Checks how refusal texts are sorted into kinds.</summary>
/// <remarks>
/// <para>Purpose: The blocked tip names the terrain only when the planner's hint says the terrain is the reason.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each planner text lands in the kind that the reference's hint would name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RouteRefusalsTests
{
    /// <summary>A land unit with no land mass at the hex is blocked by terrain.</summary>
    /// <remarks>
    /// <para>Purpose: The reference names the hovered terrain for this case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Terrain, for a land unit and for a ship sent onto land.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATerrainHintIsATerrainBlock()
    {
        Assert.Equal(RouteRefusalKind.Terrain, RouteRefusals.Classify(RouteMessages.NoPath + RouteMessages.HintNoLandMass));
        Assert.Equal(RouteRefusalKind.Terrain, RouteRefusals.Classify(RouteMessages.NoPath + RouteMessages.HintDestinationLand));
    }

    /// <summary>Other missing routes are unreachable.</summary>
    /// <remarks>
    /// <para>Purpose: The reference says Unreachable for every refusal that the terrain does not explain.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Unreachable for a different land mass, another water body, a bare refusal and an off-map hex. Other for any other text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OtherMissingRoutesAreUnreachable()
    {
        Assert.Equal(RouteRefusalKind.Unreachable, RouteRefusals.Classify(RouteMessages.NoPath + RouteMessages.HintDifferentLandMass));
        Assert.Equal(RouteRefusalKind.Unreachable, RouteRefusals.Classify(RouteMessages.NoPath + RouteMessages.HintOtherWaterBody));
        Assert.Equal(RouteRefusalKind.Unreachable, RouteRefusals.Classify(RouteMessages.NoPath));
        Assert.Equal(RouteRefusalKind.Unreachable, RouteRefusals.Classify(RouteMessages.OffMap));
        Assert.Equal(RouteRefusalKind.Other, RouteRefusals.Classify("Unit not found"));
        Assert.Equal(RouteRefusalKind.Other, RouteRefusals.Classify(null));
    }
}
