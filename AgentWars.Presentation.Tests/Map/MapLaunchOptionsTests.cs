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
    /// <para>Purpose: Global, Default relief, wide view.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The documented defaults and no problems.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DefaultsAreTheDocumentedOnes()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse([]);
        Assert.Equal(("global", "default", "wide", null, 0.0, null), (options.MapId, options.Relief, options.View, options.Look, options.Turn, options.Screenshot));
        Assert.Empty(options.Problems);
    }

    /// <summary>Every option is read.</summary>
    /// <remarks>
    /// <para>Purpose: Reads all nine options, with a decimal turn in the invariant culture.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The given values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryOptionIsRead()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["map=western_europe", "relief=high", "view=close", "look=831f9dfffffffff", "select=831969fffffffff", "battle=831f9dfffffffff", "turn=22.5", "screenshot=a.png", "measure=m.json"]);
        Assert.Equal(("western_europe", "high", "close", "831f9dfffffffff", 22.5, "a.png", "831969fffffffff"), (options.MapId, options.Relief, options.View, options.Look, options.Turn, options.Screenshot, options.Select));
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
        MapLaunchOptions options = MapLaunchOptions.Parse(["projection=miller", "veiw=close", "turn=much", "bare"]);
        Assert.Equal(4, options.Problems.Length);
        Assert.Equal(("wide", 0.0), (options.View, options.Turn));
    }

    /// <summary>A loopback http address is accepted with a measurement.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the busy option reads the address.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The address, and no problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The address.</param>
    [Theory]
    [InlineData("http://127.0.0.1:5000/")]
    [InlineData("http://localhost:5000")]
    [InlineData("http://[::1]:5000/v1/")]
    public void BusyAddressOnThisMachineIsRead(string address)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["measure=m.json", "busy=" + address]);

        Assert.Equal(new Uri(address), options.Busy);
        Assert.Empty(options.Problems);
    }

    /// <summary>An address that could leave this machine is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the busy option can never point at another machine, use another scheme or carry a sign-in.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem and no address.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The address.</param>
    [Theory]
    [InlineData("https://127.0.0.1:5000/")]
    [InlineData("http://openrouter.ai/api/v1/")]
    [InlineData("http://192.168.1.5:5000/")]
    [InlineData("http://0.0.0.0:5000/")]
    [InlineData("http://user:pw@127.0.0.1:5000/")]
    [InlineData("127.0.0.1:5000")]
    [InlineData("/api")]
    [InlineData("")]
    public void BusyAddressThatCouldLeaveThisMachineIsRefused(string address)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["measure=m.json", "busy=" + address]);

        Assert.Null(options.Busy);
        Assert.Single(options.Problems);
    }

    /// <summary>The busy option without a measurement is a problem.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the load runs only inside a measurement.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem and no address.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BusyWithoutMeasureIsAProblem()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["busy=http://127.0.0.1:5000/"]);

        Assert.Null(options.Busy);
        Assert.Single(options.Problems);
    }
}
