using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the parsing of the launch options.</summary>
/// <remarks>
/// <para>Purpose: Proves the defaults, each option, and that a bad option is reported and does not stop the parse.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapLaunchOptionsTests
{
    /// <summary>No arguments give the defaults.</summary>
    /// <remarks>
    /// <para>Purpose: Global, Miller, Default relief, wide view.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The documented defaults and no problems.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DefaultsAreTheDocumentedOnes()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse([]);
        Assert.Equal(("global", "miller", "default", "wide", null, 0.0, null), (options.MapId, options.Projection, options.Relief, options.View, options.Look, options.Turn, options.Screenshot));
        Assert.Empty(options.Problems);
    }

    /// <summary>Every option is read.</summary>
    /// <remarks>
    /// <para>Purpose: Reads all ten options, with a decimal turn in the invariant culture.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The given values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryOptionIsRead()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["map=western_europe", "projection=mercator", "relief=high", "view=close", "look=831f9dfffffffff", "select=831969fffffffff", "battle=831f9dfffffffff", "turn=22.5", "screenshot=a.png", "measure=m.json"]);
        Assert.Equal(("western_europe", "mercator", "high", "close", "831f9dfffffffff", 22.5, "a.png", "831969fffffffff"), (options.MapId, options.Projection, options.Relief, options.View, options.Look, options.Turn, options.Screenshot, options.Select));
        Assert.Equal(("831f9dfffffffff", "m.json"), (options.Battle, options.Measure));
        Assert.Empty(options.Problems);
    }

    /// <summary>Bad options are reported and the defaults stay.</summary>
    /// <remarks>
    /// <para>Purpose: A typo, a bad value and a bare word each give one message.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: Four problems and the defaults.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BadOptionsAreReported()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["projection=sinusoidal", "veiw=close", "turn=much", "bare"]);
        Assert.Equal(4, options.Problems.Length);
        Assert.Equal(("miller", "wide", 0.0), (options.Projection, options.View, options.Turn));
    }
}
