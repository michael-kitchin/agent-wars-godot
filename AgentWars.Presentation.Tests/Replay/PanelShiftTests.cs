using System.Collections.Immutable;
using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests the clamp that keeps the panel inside the map's area.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>panelShiftClamp.test.ts</c>.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PanelShiftTests
{
    /// <summary>Gives the five cases of the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Inside is unchanged, past either edge stops at the edge, a box larger than the area keeps its near edge, and an area away from zero is respected.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The reference's numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ClampsLikeTheReference()
    {
        Assert.Equal(30, PanelShift.Clamp(30, 100, 50, 0, 400));
        Assert.Equal(-100, PanelShift.Clamp(-500, 100, 50, 0, 400));
        Assert.Equal(250, PanelShift.Clamp(500, 100, 50, 0, 400));
        Assert.Equal(-100, PanelShift.Clamp(40, 100, 600, 0, 400));
        Assert.Equal(-100, PanelShift.Clamp(-300, 100, 600, 0, 400));
        Assert.Equal(-100, PanelShift.Clamp(-999, 300, 50, 200, 500));
    }
}
