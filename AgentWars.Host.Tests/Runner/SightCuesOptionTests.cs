using AgentWars.Host.Runner;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Reads the <c>--sight-cues</c> option.</summary>
/// <remarks>
/// <para>Purpose: Proves the option is on by default, takes on and off, and is refused with a load and with join.</para>
/// <para>When to use: Run it after a change to the runner options.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SightCuesOptionTests
{
    /// <summary>Reads a command line with an empty environment.</summary>
    private static RunnerOptions Parse(params string[] args) => RunnerOptions.Parse(args, _ => null);

    /// <summary>The option is on unless it is turned off.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the default and both values.</para>
    /// <para>When to use: Run it after a change to the runner options.</para>
    /// <para>Expected outcome: True by default and for on, false for off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ItIsOnUnlessTurnedOff()
    {
        Assert.True(Parse("local").SightCues);
        Assert.True(Parse("local", "--sight-cues", "on").SightCues);
        Assert.False(Parse("host", "--sight-cues", "off").SightCues);
    }

    /// <summary>It is refused with a load, with join and with another value.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a loaded match keeps its own option, and a bad value is a format error.</para>
    /// <para>When to use: Run it after a change to the runner options.</para>
    /// <para>Expected outcome: A <see cref="FormatException"/> in each case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ItIsRefusedWithALoadAJoinAndABadValue()
    {
        Assert.Throws<FormatException>(() => Parse("local", "--load", "x.sqlite", "--sight-cues", "off"));
        Assert.Throws<FormatException>(() => Parse("join", "--seat", "2", "--sight-cues", "off"));
        Assert.Throws<FormatException>(() => Parse("local", "--sight-cues", "maybe"));
    }
}
