using AgentWars.Core.Network;
using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the launch options that join a match on another computer.</summary>
/// <remarks>
/// <para>Purpose: Proves the address and the name, every bad value, every clash with the solo options, and that a password on the command line is refused and never echoed.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NetworkLaunchOptionsTests
{
    /// <summary>No network option leaves the client as it always was.</summary>
    /// <remarks>
    /// <para>Purpose: A solo launch must not change.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: No join, no name and no problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutNetworkOptionsNothingJoins()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["match=western_europe", "sides=3"]);
        Assert.Null(options.Network.Join);
        Assert.Null(options.Network.Player);
        Assert.Empty(options.Problems);
    }

    /// <summary>An address with a port, or without one, is read.</summary>
    /// <remarks>
    /// <para>Purpose: The default port fills in when none is given, as in the join screen.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The host and port, and no problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The value.</param>
    /// <param name="host">The expected host.</param>
    /// <param name="port">The expected port.</param>
    [Theory]
    [InlineData("192.168.1.20:48000", "192.168.1.20", 48000)]
    [InlineData("example.test", "example.test", HostAddress.DefaultPort)]
    [InlineData("[::1]:5000", "::1", 5000)]
    public void AnAddressIsRead(string text, string host, int port)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["join=" + text]);
        Assert.Equal(new HostAddress(host, port), options.Network.Join);
        Assert.Empty(options.Problems);
        Assert.False(options.OpensMapProof);
    }

    /// <summary>A bad address is a problem and nothing joins.</summary>
    /// <remarks>
    /// <para>Purpose: A typo never stops the program, and the sentence does not repeat what was typed.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: No join and one problem that does not hold the value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The bad value.</param>
    [Theory]
    [InlineData("")]
    [InlineData("a:b:c")]
    [InlineData("host:99999")]
    [InlineData("secret host name")]
    public void ABadAddressIsAProblem(string text)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["join=" + text]);
        Assert.Null(options.Network.Join);
        string problem = Assert.Single(options.Problems);
        Assert.Contains("'join'", problem, StringComparison.Ordinal);
        if (text.Length > 0)
        {
            Assert.DoesNotContain(text, problem, StringComparison.Ordinal);
        }
    }

    /// <summary>A player name is cleaned and kept.</summary>
    /// <remarks>
    /// <para>Purpose: The name is the one that the other players see.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The cleaned name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlayerNameIsKept()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["join=host.test", "player=Ada   Lovelace"]);
        Assert.Equal("Ada Lovelace", options.Network.Player);
        Assert.Empty(options.Problems);
    }

    /// <summary>A name that cannot be used, or one with no join, is a problem.</summary>
    /// <remarks>
    /// <para>Purpose: A reserved word or a name with no join is ignored with a sentence.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: No name and one problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The arguments.</param>
    [Theory]
    [InlineData("join=host.test", "player=you")]
    [InlineData("join=host.test", "player=   ")]
    [InlineData("player=Ada", "match=western_europe")]
    public void AnUnusableNameIsAProblem(params string[] arguments)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(arguments);
        Assert.Null(options.Network.Player);
        Assert.Contains(options.Problems, problem => problem.Contains("'player'", StringComparison.Ordinal));
    }

    /// <summary>A password on the command line is refused and never echoed.</summary>
    /// <remarks>
    /// <para>Purpose: Other programs can read a command line, so the password comes only from the environment, and no problem, no option and no later parser holds the value.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem that names the variable and not the value, and no unknown-option problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APasswordOnTheCommandLineIsRefused()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["join=host.test", "password=hunter2-long-secret"]);
        string problem = Assert.Single(options.Problems);
        Assert.Contains(NetworkLaunchOptions.PasswordVariable, problem, StringComparison.Ordinal);
        Assert.DoesNotContain("hunter2", problem, StringComparison.Ordinal);
        Assert.DoesNotContain("hunter2", options.ToString(), StringComparison.Ordinal);
        Assert.Equal(new HostAddress("host.test", HostAddress.DefaultPort), options.Network.Join);
    }

    /// <summary>A password is refused without a join too, and in any letter case.</summary>
    /// <remarks>
    /// <para>Purpose: The refusal does not depend on the other options.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem, no echo.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APasswordIsRefusedWithoutAJoin()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["PassWord=top-secret-value"]);
        string problem = Assert.Single(options.Problems);
        Assert.DoesNotContain("top-secret-value", problem, StringComparison.Ordinal);
    }

    /// <summary>Every solo option clashes with a join.</summary>
    /// <remarks>
    /// <para>Purpose: The join wins, and the clashing option is ignored with a problem, as the other clashes are.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The address is kept, the solo option has no effect and its name is in a problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="clash">The clashing argument.</param>
    /// <param name="name">Its name.</param>
    [Theory]
    [InlineData("match=western_europe", "match")]
    [InlineData("map=global", "map")]
    [InlineData("recording=C:/x/y.agentwars", "recording")]
    [InlineData("load=C:/x/y.sqlite", "load")]
    [InlineData("select=831f9dfffffffff", "select")]
    [InlineData("sides=3", "sides")]
    [InlineData("observe=on", "observe")]
    [InlineData("seed=4", "seed")]
    [InlineData("battles=off", "battles")]
    [InlineData("ai-only-battles=balanced", "ai-only-battles")]
    public void EverySoloOptionClashesWithAJoin(string clash, string name)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["join=host.test", clash]);
        Assert.NotNull(options.Network.Join);
        Assert.Null(options.Match);
        Assert.Null(options.Recording);
        Assert.Null(options.Load);
        Assert.False(options.OpensMapProof);
        Assert.Contains(options.Problems, problem => problem.Contains($"'{name}'", StringComparison.Ordinal) && problem.Contains("join=", StringComparison.Ordinal));
        Assert.DoesNotContain("C:/x", string.Join('\n', options.Problems), StringComparison.Ordinal);
    }

    /// <summary>The options that change nothing about what is shown still work with a join.</summary>
    /// <remarks>
    /// <para>Purpose: A screenshot and a relief setting are not match options.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: They are kept and no problem is reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ScreenshotAndReliefWorkWithAJoin()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["join=host.test", "screenshot=a.png", "relief=off", "matches=m"]);
        Assert.Equal("a.png", options.Screenshot);
        Assert.Equal("off", options.Relief);
        Assert.Equal("m", options.Matches);
        Assert.Empty(options.Problems);
        Assert.False(options.OpensMapProof);
    }
}
