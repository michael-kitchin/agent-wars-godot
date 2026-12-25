using AgentWars.Presentation.Map;
using AgentWars.Presentation.Splash;

namespace AgentWars.Presentation.Tests.Splash;

/// <summary>Tests the splash's subtitle and when it shows.</summary>
/// <remarks>
/// <para>Purpose: Proves the text for each kind of version, and that only a start that opens the title screen shows the splash.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SplashModelTests
{
    /// <summary>The subtitle carries the version's three numbers in capitals.</summary>
    /// <remarks>
    /// <para>Purpose: A build with no version says so, and a pre-release part and build text are dropped.</para>
    /// <para>When to use: Run after a change to the subtitle.</para>
    /// <para>Expected outcome: The documented text for each input.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(null, "AGENT WARS (DEVELOPMENT BUILD)")]
    [InlineData("", "AGENT WARS (DEVELOPMENT BUILD)")]
    [InlineData("1.0.0", "AGENT WARS (DEVELOPMENT BUILD)")]
    [InlineData("0.1.0-preview.1+abc", "AGENT WARS (V0.1.0)")]
    [InlineData("2.10.3", "AGENT WARS (V2.10.3)")]
    [InlineData("1.2", "AGENT WARS (V1.2)")]
    public void TheSubtitleNamesTheVersion(string? version, string subtitle) => Assert.Equal(subtitle, SplashModel.Subtitle(version));

    /// <summary>A start that opens the title screen shows the splash.</summary>
    /// <remarks>
    /// <para>Purpose: Options that only shape a later match leave the title screen, and so the splash.</para>
    /// <para>When to use: Run after a change to the rule or the parser.</para>
    /// <para>Expected outcome: True, with no option problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData]
    [InlineData("sides=3")]
    [InlineData("models=http://127.0.0.1:1")]
    [InlineData("docshot=splash-screen", "screenshot=a.png")]
    public void ATitleScreenStartShowsTheSplash(params string[] arguments)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(arguments);

        Assert.Empty(options.Problems);
        Assert.True(SplashModel.ShowsFor(options));
    }

    /// <summary>A start that opens something else, or takes a picture or a measurement, shows no splash.</summary>
    /// <remarks>
    /// <para>Purpose: Each option is given with what it needs, so no case passes because the parser dropped it.</para>
    /// <para>When to use: Run after a change to the rule or the parser.</para>
    /// <para>Expected outcome: False, with no option problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("match=western_europe")]
    [InlineData("load=a.sqlite")]
    [InlineData("recording=a.agentwars")]
    [InlineData("join=127.0.0.1")]
    [InlineData("host=on")]
    [InlineData("screenshot=a.png")]
    [InlineData("measure=a.json")]
    [InlineData("buildtime=a.json", "load=a.sqlite")]
    [InlineData("panel=settings-about", "screenshot=a.png")]
    [InlineData("docshot=title-screen", "screenshot=a.png")]
    [InlineData("map=global")]
    public void OtherStartsShowNoSplash(params string[] arguments)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(arguments);

        Assert.Empty(options.Problems);
        Assert.False(SplashModel.ShowsFor(options));
    }
}
