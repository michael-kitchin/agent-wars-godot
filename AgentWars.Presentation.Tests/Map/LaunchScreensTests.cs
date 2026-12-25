using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests which starts open the title screen.</summary>
/// <remarks>
/// <para>Purpose: Proves that the rule the client and the splash share keeps each start's screen.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LaunchScreensTests
{
    /// <summary>A match, a load, a recording, a join and the new-game screen each open something else.</summary>
    /// <remarks>
    /// <para>Purpose: Options that shape a match, and hosting, leave the title rule's answer as it was.</para>
    /// <para>When to use: Run after a change to the rule.</para>
    /// <para>Expected outcome: The documented answer for each start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(true)]
    [InlineData(true, "sides=3")]
    [InlineData(true, "host=on")]
    [InlineData(false, "match=western_europe")]
    [InlineData(false, "load=a.sqlite")]
    [InlineData(false, "recording=a.agentwars")]
    [InlineData(false, "join=127.0.0.1")]
    [InlineData(false, "sides=3", "screenshot=a.png")]
    public void TheTitleScreenOpensOnlyForAPlainStart(bool opens, params string[] arguments) =>
        Assert.Equal(opens, LaunchScreens.OpensTitleScreen(MapLaunchOptions.Parse(arguments)));
}
