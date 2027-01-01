using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Battles;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests where a model starts on a slope.</summary>
/// <remarks>
/// <para>Purpose: Proves that a merged block starts at the lowest ground under it and keeps its roof.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SlopedBaseTests
{
    /// <summary>A model on flat or sloping ground starts where it should, and its roof stays over its middle.</summary>
    [Fact]
    public void AMergedBlockStartsAtTheLowestGround()
    {
        SurfaceFrame frame = BattleSamples.LocalFrame();
        var ground = new DrawnGround(GroundFactory.Surface(frame, (column, _) => column * 20.0), 1.0);
        var spot = new HintSpot(new WorldPoint(0.0, 0.0), 0.0, 0.5, 0.0) { Width = 2.0, Height = 2.0 };
        double middle = ground.HeightAt(0.0, 0.0);

        Assert.Equal((middle, 1.0), SlopedBase.Of(ground, spot, 1.0));

        (double low, double height) = SlopedBase.Of(ground, spot with { OnLowestGround = true }, 1.0);

        Assert.Equal(ground.HeightAt(-1.0, 0.0), low, 6);
        Assert.Equal(middle + 1.0, low + height, 6);
        Assert.True(low < middle);
    }
}
