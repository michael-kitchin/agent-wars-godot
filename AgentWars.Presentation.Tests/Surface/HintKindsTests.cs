using AgentWars.Core.Terrain;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests the table of terrain hints.</summary>
/// <remarks>
/// <para>Purpose: Every class but coastal, mountain and water has hints, every hint is lower than a coin's underside, and sizes are sane.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HintKindsTests
{
    /// <summary>Each terrain class has the hints that the look lists.</summary>
    /// <remarks>
    /// <para>Purpose: Coastal, mountain and water ground have none, and the others have at least one kind with a positive count.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The table matches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryClassButThreeHasHints()
    {
        foreach (TerrainKind terrain in Enum.GetValues<TerrainKind>())
        {
            bool none = terrain is TerrainKind.Coastal or TerrainKind.Mountain or TerrainKind.Water;
            Assert.Equal(none, HintKinds.For(terrain).IsEmpty);
            Assert.All(HintKinds.For(terrain), entry => Assert.True(entry.PerHex > 0));
        }
    }

    /// <summary>Every hint is lower than a coin's underside.</summary>
    /// <remarks>
    /// <para>Purpose: A hint never reaches a coin, which hovers 3.3 units up with a radius of 1.6.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The tallest hint is under 1.7 units, and sizes are positive with low at most high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HintsAreLowAndSizedSanely()
    {
        foreach (HintKind kind in Enum.GetValues<HintKind>())
        {
            (double low, double high) = HintKinds.SizeOf(kind);
            Assert.InRange(low, 1e-6, high);
            Assert.True(high * HintKinds.HeightShare(kind) < TokenPlacement.Hover - TokenPlacement.Radius);
            Assert.True(HintKinds.ShownUntil(kind) > 0.0);
        }
    }
}
