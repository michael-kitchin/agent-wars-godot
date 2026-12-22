using System.Net;
using System.Net.Sockets;

namespace AgentWars.Host.Transports;

/// <summary>The group of addresses that one computer can use, as one key.</summary>
/// <remarks>
/// <para>Purpose: Limits are counted for each computer and not for each address, and one computer can use any number of addresses in an IPv6 network of 64 bits.</para>
/// <para>When to use: By every limit for one address, such as the handshakes that run at once.</para>
/// <para>Expected outcome: An IPv4 address, also when it arrives as IPv6 in the mapped form, counts as itself. Any other IPv6 address counts as the first 64 bits.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AddressGroup
{
    /// <summary>Gives the key of an address.</summary>
    /// <remarks>
    /// <para>Purpose: The same text for every address that counts as the same one.</para>
    /// <para>When to use: When a connection is accepted.</para>
    /// <para>Expected outcome: Text such as <c>4:10.0.0.5</c> or <c>6:20010db800010002</c>, which holds no more than the address. Never log it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The address of the peer.</param>
    public static string KeyOf(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            return "4:" + address;
        }

        byte[] bytes = address.GetAddressBytes();
        return "6:" + Convert.ToHexString(bytes, 0, 8);
    }
}
