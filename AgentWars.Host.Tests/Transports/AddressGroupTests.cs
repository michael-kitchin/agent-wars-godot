using System.Net;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Checks which addresses count as one address and which addresses are listed as the computer's own.</summary>
/// <remarks>
/// <para>Purpose: The limits for one address must not be avoided by an IPv6 network of 64 bits or by the mapped form of an IPv4 address, and the list for the host must hold only usable addresses.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AddressGroupTests
{
    /// <summary>An IPv4 address counts as itself, also in the mapped IPv6 form.</summary>
    [Fact]
    public void AnIPv4AddressIsOneAddressAlsoWhenItArrivesAsIPv6()
    {
        Assert.Equal(AddressGroup.KeyOf(IPAddress.Parse("10.1.2.3")), AddressGroup.KeyOf(IPAddress.Parse("::ffff:10.1.2.3")));
        Assert.NotEqual(AddressGroup.KeyOf(IPAddress.Parse("10.1.2.3")), AddressGroup.KeyOf(IPAddress.Parse("10.1.2.4")));
    }

    /// <summary>Two IPv6 addresses of one network of 64 bits are one address, and another network is another.</summary>
    [Fact]
    public void TwoIPv6AddressesOfOneNetworkAreOneAddress()
    {
        Assert.Equal(AddressGroup.KeyOf(IPAddress.Parse("2001:db8:1:2::1")), AddressGroup.KeyOf(IPAddress.Parse("2001:db8:1:2:aaaa:bbbb:cccc:dddd")));
        Assert.NotEqual(AddressGroup.KeyOf(IPAddress.Parse("2001:db8:1:2::1")), AddressGroup.KeyOf(IPAddress.Parse("2001:db8:1:3::1")));
        Assert.NotEqual(AddressGroup.KeyOf(IPAddress.Parse("10.0.0.1")), AddressGroup.KeyOf(IPAddress.Parse("::10.0.0.1")));
    }

    /// <summary>The computer's own addresses leave out what only works here, and list private addresses first.</summary>
    [Fact]
    public void OwnAddressesAreFilteredAndOrdered()
    {
        string[] found = ["fe80::1", "2001:db8::5", "8.8.4.4", "127.0.0.1", "169.254.7.7", "192.168.1.9", "::1", "0.0.0.0", "10.0.0.2", "172.16.0.4", "172.32.0.4", "::ffff:192.168.1.9", "ff02::1", "239.1.1.1", "192.168.1.9"];

        IReadOnlyList<IPAddress> own = OwnAddresses.Order(found.Select(IPAddress.Parse));

        Assert.Equal(["192.168.1.9", "10.0.0.2", "172.16.0.4", "8.8.4.4", "172.32.0.4", "2001:db8::5"], own.Select(address => address.ToString()));
    }

    /// <summary>Reading the interfaces never throws and never returns an address that is unusable.</summary>
    [Fact]
    public void ReadingTheInterfacesReturnsOnlyUsableAddresses() =>
        Assert.All(OwnAddresses.Read(), address => Assert.False(IPAddress.IsLoopback(address) || address.IsIPv6LinkLocal));
}
