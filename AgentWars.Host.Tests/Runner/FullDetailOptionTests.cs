using AgentWars.Host.Runner;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Reads the <c>--full-detail</c> option.</summary>
/// <remarks>
/// <para>Purpose: Proves the switch is off by default, takes on and off, works with and without a load, and refuses another value.</para>
/// <para>When to use: Run it after a change to the runner options.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FullDetailOptionTests
{
    /// <summary>Reads a command line with an empty environment.</summary>
    private static RunnerOptions Parse(params string[] args) => RunnerOptions.Parse(args, _ => null);

    /// <summary>The switch is off unless it is given.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the default.</para>
    /// <para>When to use: Run it after a change to the runner options.</para>
    /// <para>Expected outcome: False by default and for off, true for on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ItIsOffUnlessAskedFor()
    {
        Assert.False(Parse("local").FullDetail);
        Assert.False(Parse("local", "--full-detail", "off").FullDetail);
        Assert.True(Parse("local", "--full-detail", "on").FullDetail);
    }

    /// <summary>It is allowed with a load.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a loaded match can keep full detail from here on.</para>
    /// <para>When to use: Run it after a change to the load options.</para>
    /// <para>Expected outcome: True with <c>--load</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ItIsAllowedWithALoad() => Assert.True(Parse("local", "--load", "x.sqlite", "--full-detail", "on").FullDetail);

    /// <summary>Another value is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a bad value is a format error, which gives exit 2 with the usage line.</para>
    /// <para>When to use: Run it after a change to the runner options.</para>
    /// <para>Expected outcome: A <see cref="FormatException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherValueIsRefused() => Assert.Throws<FormatException>(() => Parse("local", "--full-detail", "yes"));
}
