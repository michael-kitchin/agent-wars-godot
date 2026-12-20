using AgentWars.Core.Network;
using AgentWars.Host.Runner;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Checks the console options for playing between computers.</summary>
/// <remarks>
/// <para>Purpose: Proves a host listens on this computer unless it is told otherwise, that the password comes only from the environment and is never echoed, and that each option belongs to one mode.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NetworkOptionsTests
{
    /// <summary>Reads an environment that holds one variable.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests from reading the real environment.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A reader of a made-up environment.</para>
    /// </remarks>
    /// <param name="password">The value of the password variable, or null.</param>
    private static Func<string, string?> Environment(string? password) =>
        name => string.Equals(name, NetworkOptions.PasswordVariable, StringComparison.Ordinal) ? password : null;

    /// <summary>A host listens on this computer by default.</summary>
    [Fact]
    public void AHostListensOnThisComputerByDefault()
    {
        RunnerOptions options = RunnerOptions.Parse(["host"], Environment(null));

        Assert.Equal(ListenScope.ThisComputer, options.Network.Listen);
        Assert.Null(options.Network.Password);
    }

    /// <summary>The network scope is explicit.</summary>
    [Fact]
    public void ListeningOnTheNetworkIsExplicit()
    {
        Assert.Equal(ListenScope.EveryNetwork, RunnerOptions.Parse(["host", "--listen", "network"], Environment(null)).Network.Listen);
        Assert.Equal(ListenScope.ThisComputer, RunnerOptions.Parse(["host", "--listen", "this-computer"], Environment(null)).Network.Listen);
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["host", "--listen", "everywhere"], Environment(null)));
    }

    /// <summary>The password comes from the environment, and a password that is too long is refused without being repeated.</summary>
    [Fact]
    public void ThePasswordComesFromTheEnvironmentAndIsNeverEchoed()
    {
        string tooLong = new('x', 65);

        Assert.Equal("secret value", RunnerOptions.Parse(["host"], Environment("secret value")).Network.Password);
        FormatException problem = Assert.Throws<FormatException>(() => RunnerOptions.Parse(["host"], Environment(tooLong)));
        Assert.DoesNotContain(tooLong, problem.Message, StringComparison.Ordinal);
        Assert.Contains(NetworkOptions.PasswordVariable, problem.Message, StringComparison.Ordinal);
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["host", "--password", "secret value"], Environment(null)));
    }

    /// <summary>A joiner takes an address with an optional port, and each option is refused in the other mode.</summary>
    [Fact]
    public void AJoinerTakesAnAddressAndEachOptionBelongsToOneMode()
    {
        RunnerOptions withPort = RunnerOptions.Parse(["join", "--seat", "2", "--address", "example.test:47801"], Environment(null));
        RunnerOptions withoutPort = RunnerOptions.Parse(["join", "--seat", "2", "--port", "47802", "--address", "192.0.2.7"], Environment(null));

        Assert.Equal(new HostAddress("example.test", 47801), withPort.Network.Address);
        Assert.Equal(new HostAddress("192.0.2.7", 47802), withoutPort.Network.Address);
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["join", "--seat", "2", "--address", "not an address!"], Environment(null)));
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["join", "--seat", "2", "--listen", "network"], Environment(null)));
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["host", "--address", "192.0.2.7"], Environment(null)));
        Assert.Throws<FormatException>(() => RunnerOptions.Parse(["local", "--listen", "network"], Environment(null)));
    }
}
