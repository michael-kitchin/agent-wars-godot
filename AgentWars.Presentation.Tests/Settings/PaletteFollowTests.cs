using AgentWars.Presentation.Map;
using AgentWars.Presentation.Settings;

namespace AgentWars.Presentation.Tests.Settings;

/// <summary>Checks when a preference change asks for another palette.</summary>
/// <remarks>
/// <para>Purpose: A relief or volume change must never swap the palette that a launch option named, and a change of the palette setting must always apply.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PaletteFollowTests
{
    /// <summary>Without a launch option every change names the saved palette.</summary>
    /// <remarks>
    /// <para>Purpose: The setting decides, and the holder drops repeats.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The saved palette each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutALaunchOptionTheSettingAlwaysDecides()
    {
        var follow = new PaletteFollow(false, MapPalettes.Calm.Name);
        var preferences = new ClientPreferences { PaletteName = MapPalettes.Calm.Name };
        Assert.Same(MapPalettes.Calm, follow.Next(preferences));
        Assert.Same(MapPalettes.Calm, follow.Next(preferences with { Volume = 10 }));
    }

    /// <summary>With a launch option only a renamed palette setting asks.</summary>
    /// <remarks>
    /// <para>Purpose: The launch option wins until the player picks another palette.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No request for the saved name at the start or for another preference, and a request for a new name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithALaunchOptionOnlyARenamedPaletteAsks()
    {
        var follow = new PaletteFollow(true, MapPalettes.Calm.Name);
        var saved = new ClientPreferences { PaletteName = MapPalettes.Calm.Name };
        Assert.Null(follow.Next(saved));
        Assert.Null(follow.Next(saved with { Volume = 10 }));
        Assert.Same(MapPalettes.Classic, follow.Next(saved with { PaletteName = MapPalettes.Classic.Name }));
        Assert.Null(follow.Next(saved with { PaletteName = MapPalettes.Classic.Name, Volume = 20 }));
    }
}
