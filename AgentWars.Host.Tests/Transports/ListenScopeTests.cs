using System.Net;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Checks which address each listen scope binds, without opening a socket.</summary>
/// <remarks>
/// <para>Purpose: Listening beyond this computer must stay an explicit choice, and one class chooses the address, so a test can prove the choice without binding anything.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ListenScopeTests
{
    /// <summary>This computer maps to the IPv4 loopback address on every system.</summary>
    /// <param name="ipv6">Whether the system supports IPv6.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ThisComputerIsLoopbackWhateverTheSystemSupports(bool ipv6) =>
        Assert.Equal(IPAddress.Loopback, ListenAddresses.For(ListenScope.ThisComputer, ipv6));

    /// <summary>Every network maps to all interfaces, on IPv6 only where the system has it.</summary>
    [Fact]
    public void EveryNetworkIsAllInterfacesOnTheFamilyThatTheSystemHas()
    {
        Assert.Equal(IPAddress.IPv6Any, ListenAddresses.For(ListenScope.EveryNetwork, true));
        Assert.Equal(IPAddress.Any, ListenAddresses.For(ListenScope.EveryNetwork, false));
        Assert.True(ListenAddresses.NeedsDualMode(IPAddress.IPv6Any));
        Assert.False(ListenAddresses.NeedsDualMode(IPAddress.Any));
        Assert.False(ListenAddresses.NeedsDualMode(IPAddress.Loopback));
    }

    /// <summary>A value that is not a scope is refused, so no cast can reach another interface.</summary>
    [Fact]
    public void AnUnknownScopeIsRefused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ListenAddresses.For((ListenScope)7, true));

    /// <summary>The listener's default, and the default of the system call, is this computer.</summary>
    [Fact]
    public void TheDefaultScopeIsThisComputer()
    {
        Assert.Equal(IPAddress.Loopback, ListenAddresses.For(default));
        using var listener = new SocketListener(0);
        Assert.Equal(IPAddress.Loopback, listener.Address);
    }
}
