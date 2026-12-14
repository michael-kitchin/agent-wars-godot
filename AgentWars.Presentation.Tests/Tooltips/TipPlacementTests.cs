using AgentWars.Presentation.Map;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Tooltips;

/// <summary>Tests where a tip is placed.</summary>
/// <remarks>
/// <para>Purpose: Each rule of Electron's tips is proved.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TipPlacementTests
{
    /// <summary>The tip sits 12 pixels right of and below the point when it fits.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FitsRightAndBelow() => Assert.Equal(new PlanePoint(112, 212), TipPlacement.Place(new PlanePoint(100, 200), 50, 20, 800, 600));

    /// <summary>At the right edge the tip flips to the left of the point.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FlipsAtTheRightEdge() => Assert.Equal(new PlanePoint(738, 212), TipPlacement.Place(new PlanePoint(780, 200), 30, 20, 800, 600));

    /// <summary>At the bottom edge the tip flips above the point.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FlipsAtTheBottomEdge() => Assert.Equal(new PlanePoint(112, 558), TipPlacement.Place(new PlanePoint(100, 590), 50, 20, 800, 600));

    /// <summary>At the corner it flips on both axes.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FlipsAtTheCorner() => Assert.Equal(new PlanePoint(738, 558), TipPlacement.Place(new PlanePoint(780, 590), 30, 20, 800, 600));

    /// <summary>A tip too large for either side keeps to the left and top edge.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the tips.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LargeTipKeepsToTheEdge() => Assert.Equal(new PlanePoint(0, 0), TipPlacement.Place(new PlanePoint(10, 10), 900, 700, 800, 600));
}
