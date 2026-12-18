using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace AgentWars.Host.Transports;

/// <summary>The network addresses of this computer that another computer could use.</summary>
/// <remarks>
/// <para>Purpose: Shows the host which addresses to give to the other players. It reads this computer's own interfaces only and contacts nothing, so the host's public address stays unknown to the game.</para>
/// <para>When to use: By the screen where the host opens the match to players.</para>
/// <para>Expected outcome: Private IPv4 addresses first, then other IPv4 addresses, then IPv6 addresses. Loopback, link-local, unspecified and multicast addresses are left out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OwnAddresses
{
    /// <summary>Reads the addresses of the interfaces that are up.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the unicast addresses of this computer and orders them.</para>
    /// <para>When to use: When the host screen opens.</para>
    /// <para>Expected outcome: The ordered list, empty when no network is up or the system refuses to say.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<IPAddress> Read()
    {
        try
        {
            IEnumerable<IPAddress> found = NetworkInterface.GetAllNetworkInterfaces()
                .Where(network => network.OperationalStatus == OperationalStatus.Up && network.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .SelectMany(network => network.GetIPProperties().UnicastAddresses.Select(unicast => unicast.Address));
            return Order(found);
        }
        catch (Exception exception) when (exception is NetworkInformationException or PlatformNotSupportedException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>Filters and orders addresses.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the rule apart from the system call, so a test can check it with made-up addresses.</para>
    /// <para>When to use: By <see cref="Read"/> and by tests.</para>
    /// <para>Expected outcome: Usable addresses without duplicates, private IPv4 first, then public IPv4, then IPv6, each group in the order given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="addresses">The addresses found.</param>
    public static IReadOnlyList<IPAddress> Order(IEnumerable<IPAddress> addresses)
    {
        ArgumentNullException.ThrowIfNull(addresses);
        List<IPAddress> usable = [.. addresses.Select(Plain).Where(IsUsable).DistinctBy(address => address.ToString())];
        return
        [
            .. usable.Where(address => address.AddressFamily == AddressFamily.InterNetwork && IsPrivate(address)),
            .. usable.Where(address => address.AddressFamily == AddressFamily.InterNetwork && !IsPrivate(address)),
            .. usable.Where(address => address.AddressFamily == AddressFamily.InterNetworkV6),
        ];
    }

    /// <summary>Gives the IPv4 form of a mapped address.</summary>
    /// <remarks>
    /// <para>Purpose: Lists one computer once.</para>
    /// <para>When to use: By <see cref="Order"/>.</para>
    /// <para>Expected outcome: The address, as IPv4 when it was mapped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The address.</param>
    private static IPAddress Plain(IPAddress address) => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

    /// <summary>Tells whether another computer could use the address.</summary>
    /// <remarks>
    /// <para>Purpose: Drops addresses that only work on this computer or on one link.</para>
    /// <para>When to use: By <see cref="Order"/>.</para>
    /// <para>Expected outcome: False for loopback, unspecified, multicast, link-local and IPv4 addresses of the 169.254 range.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The address.</param>
    private static bool IsUsable(IPAddress address)
    {
        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any) || address.Equals(IPAddress.None))
        {
            return false;
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return !address.IsIPv6LinkLocal && !address.IsIPv6Multicast && !address.IsIPv6SiteLocal;
        }

        byte[] bytes = address.GetAddressBytes();
        return address.AddressFamily == AddressFamily.InterNetwork && !(bytes[0] == 169 && bytes[1] == 254) && bytes[0] < 224;
    }

    /// <summary>Tells whether an IPv4 address is in a private range.</summary>
    /// <remarks>
    /// <para>Purpose: A private address is the one a player on the same network needs.</para>
    /// <para>When to use: By <see cref="Order"/>.</para>
    /// <para>Expected outcome: True for 10.0.0.0/8, 172.16.0.0/12 and 192.168.0.0/16.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The IPv4 address.</param>
    private static bool IsPrivate(IPAddress address)
    {
        byte[] bytes = address.GetAddressBytes();
        return bytes[0] == 10 || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31) || (bytes[0] == 192 && bytes[1] == 168);
    }
}
