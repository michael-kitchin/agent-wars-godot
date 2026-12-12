namespace HexToy.Logic.Tests;

/// <summary>Checks the parsing contract of <see cref="LaunchOptions"/>.</summary>
/// <remarks>
/// <para>Purpose: Proves the defaults, both roles, and that every kind of bad argument is rejected by name.</para>
/// <para>When to use: Runs with the logic tests.</para>
/// <para>Expected outcome: All cases pass.</para>
/// </remarks>
public sealed class LaunchOptionsTests
{
    /// <summary>Checks that no arguments mean playing alone on the default port.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the defaults.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: Solo on port 47820.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoArgumentsMeansSoloOnDefaultPort() =>
        Assert.Equal(new LaunchOptions(PeerRole.Solo, 47820), LaunchOptions.Parse([]));

    /// <summary>Checks both roles together with a port.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the happy path of each role.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: The role and port as given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("host", PeerRole.Host)]
    [InlineData("join", PeerRole.Join)]
    public void ParsesRoleAndPort(string role, PeerRole expected) =>
        Assert.Equal(new LaunchOptions(expected, 5000), LaunchOptions.Parse([$"--role={role}", "--port=5000"]));

    /// <summary>Checks that each kind of invalid argument throws and names the argument.</summary>
    /// <remarks>
    /// <para>Purpose: Proves nothing invalid is silently accepted.</para>
    /// <para>When to use: Runs with the logic tests.</para>
    /// <para>Expected outcome: An <see cref="ArgumentException"/> whose message holds the argument.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("--fast")]
    [InlineData("--role=spectator")]
    [InlineData("--role=")]
    [InlineData("--port=0")]
    [InlineData("--port=65536")]
    [InlineData("--port=-5")]
    [InlineData("--port=abc")]
    public void InvalidArgumentsThrowAndNameTheArgument(string argument)
    {
        var exception = Assert.Throws<ArgumentException>(() => LaunchOptions.Parse([argument]));

        Assert.Contains(argument, exception.Message, StringComparison.Ordinal);
    }
}
