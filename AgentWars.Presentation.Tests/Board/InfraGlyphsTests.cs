using System.Collections.Immutable;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests where the glyphs of a hex with a build panel stand.</summary>
/// <remarks>
/// <para>Purpose: They leave the camera's side of the hex to the panel.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class InfraGlyphsTests
{
    /// <summary>Without a panel the layout is the usual one at any turn.</summary>
    [Fact]
    public void WithoutAPanelNothingMoves() =>
        Assert.Equal<GlyphPlace>(InfraGlyphs.Layout(10.0, true, true, false), InfraGlyphs.Layout(10.0, true, true, false, 135.0, false));

    /// <summary>With a panel every glyph is on the far side of the center from the camera.</summary>
    /// <param name="yaw">The camera's turn.</param>
    [Theory]
    [InlineData(0.0)]
    [InlineData(90.0)]
    [InlineData(200.0)]
    public void WithAPanelTheGlyphsStandOnTheFarSide(double yaw)
    {
        (double nearX, double nearZ) = CameraPose.Rotate(0.0, 1.0, yaw);
        foreach (bool close in new[] { false, true })
        {
            ImmutableArray<GlyphPlace> places = InfraGlyphs.Layout(10.0, true, true, close, yaw, true);
            Assert.Equal(2, places.Length);
            Assert.All(places, place => Assert.True((place.Right * nearX) + (-place.Up * nearZ) < 0.0));
        }
    }
}
