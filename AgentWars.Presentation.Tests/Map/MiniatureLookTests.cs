using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests where the miniature look blurs.</summary>
/// <remarks>
/// <para>Purpose: The blur must show near and at the fullest tilt and never where the camera looks down.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class MiniatureLookTests
{
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <param name="maps">The fixture.</param>
    public MiniatureLookTests(MapFixture maps) => _maps = maps;

    /// <summary>The miniature look is on with nothing saved, and its launch option word switches it off.</summary>
    [Fact]
    public void TheMiniatureLookIsOnByDefaultAndCanBeSwitchedOff()
    {
        Assert.True(EffectSet.IsOn(LookEffect.Miniature, new HashSet<LookEffect>(), default));
        Assert.Equal([LookEffect.Miniature], MapLaunchOptions.Parse(["effects-off=miniature"]).EffectsOff);
    }

    /// <summary>The blur is drawn under the streets, which it would otherwise paint away, and under every line.</summary>
    [Fact]
    public void TheBlurLiesUnderTheStreetsAndTheBorders() =>
        Assert.True(MapDrawOrder.MiniatureBlur < MapDrawOrder.StreetGrid && MapDrawOrder.StreetGrid < MapDrawOrder.StateBorders);

    /// <summary>No blur from 70 degrees up, the full blur from 60 down.</summary>
    [Theory]
    [InlineData(90.0, 0.0)]
    [InlineData(70.0, 0.0)]
    [InlineData(65.0, 0.5)]
    [InlineData(60.0, 1.0)]
    [InlineData(55.0, 1.0)]
    public void TheStrengthFollowsTheTilt(double tilt, double expected) => Assert.Equal(expected, MiniatureLook.Strength(tilt), 9);

    /// <summary>The strength never falls as the camera tilts more.</summary>
    [Fact]
    public void TheStrengthRisesAsTheCameraTilts()
    {
        double before = 0.0;
        for (double tilt = 72.0; tilt >= 58.0; tilt -= 0.25)
        {
            double strength = MiniatureLook.Strength(tilt);
            Assert.True(strength >= before, $"The strength falls at {tilt} degrees.");
            before = strength;
        }
    }

    /// <summary>The widest view of the global map has no blur, and the closest view has the full one.</summary>
    [Fact]
    public void TheWidestViewLooksDownAndTheClosestIsBlurred()
    {
        SurfaceFrame global = _maps.MillerSurface("global").Frame;
        double widest = new CameraLimits(global.WorldWidth, global.WorldDepth, global.Wraps, 16.0 / 9.0).MaxDistance;
        double close = CameraPose.MinDistance;

        Assert.Equal(0.0, MiniatureLook.Strength(CameraPose.TiltAt(widest)));
        Assert.Equal(1.0, MiniatureLook.Strength(CameraPose.TiltAt(close)));
    }
}
