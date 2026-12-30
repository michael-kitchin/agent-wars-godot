using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Reads the <c>--step-losses</c> option and the dedicated host's <c>step-losses</c>.</summary>
/// <remarks>
/// <para>Purpose: Proves the option takes on and off, is refused with a load and with join, and reaches a dedicated host's settings.</para>
/// <para>When to use: Run it after a change to the runner options or the settings file.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StepLossesOptionTests
{
    /// <summary>A dedicated host's file with the option on.</summary>
    private const string OnFile = """{ "map": "western_europe", "step-losses": "on", "seats": [ { "kind": "human" }, { "kind": "ai" } ] }""";

    /// <summary>Reads a command line with an empty environment.</summary>
    private static RunnerOptions Parse(params string[] args) => RunnerOptions.Parse(args, _ => null);

    /// <summary>The console takes on and off.</summary>
    [Fact]
    public void TheConsoleTakesOnAndOff()
    {
        Assert.True(Parse("local", "--step-losses", "on").StepLosses);
        Assert.False(Parse("host", "--step-losses", "off").StepLosses);
        Assert.True(Parse("local").StepLosses);
        Assert.True(DedicatedSettings.Parse("""{ "map": "western_europe", "seats": [ { "kind": "human" }, { "kind": "ai" } ] }""", false, RunnerEnvironment.None).StepLosses);
    }

    /// <summary>It is refused with a load, with join and with another value.</summary>
    [Fact]
    public void ItIsRefusedWithALoadAJoinAndABadValue()
    {
        Assert.Throws<FormatException>(() => Parse("local", "--load", "x.sqlite", "--step-losses", "on"));
        Assert.Throws<FormatException>(() => Parse("join", "--seat", "2", "--step-losses", "on"));
        Assert.Throws<FormatException>(() => Parse("local", "--step-losses", "maybe"));
    }

    /// <summary>A settings file turns it on, and a load refuses it.</summary>
    [Fact]
    public void ASettingsFileTurnsItOnAndALoadRefusesIt()
    {
        Assert.True(DedicatedSettings.Parse(OnFile, false, RunnerEnvironment.None).StepLosses);
        FormatException refused = Assert.Throws<FormatException>(() => DedicatedSettings.Parse("""{ "step-losses": "on" }""", true, RunnerEnvironment.None));
        Assert.Contains("step-losses cannot be set with --load", refused.Message, StringComparison.Ordinal);
    }
}
