using System.Net;
using System.Net.Sockets;

namespace AgentWars.Host.Transports;

/// <summary>Maps a <see cref="ListenScope"/> to the address that a listener binds.</summary>
/// <remarks>
/// <para>Purpose: The one class that chooses a bind address, so a test can check the choice without opening a socket and nothing else can bind an interface by accident.</para>
/// <para>When to use: By <see cref="SocketListener"/> when it starts.</para>
/// <para>Expected outcome: The loopback address for this computer, and for every network the address of all interfaces, on IPv6 in dual mode when the system has IPv6.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ListenAddresses
{
    /// <summary>Chooses the bind address for the scope on this system.</summary>
    /// <remarks>
    /// <para>Purpose: Reads whether the system supports IPv6 and gives the answer to <see cref="For(ListenScope, bool)"/>.</para>
    /// <para>When to use: By <see cref="SocketListener"/>.</para>
    /// <para>Expected outcome: The address to bind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scope">How far to listen.</param>
    /// <exception cref="ArgumentOutOfRangeException">The scope is not a known value.</exception>
    public static IPAddress For(ListenScope scope) => For(scope, Socket.OSSupportsIPv6);

    /// <summary>Chooses the bind address for the scope.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the whole mapping, with the system's IPv6 support as a parameter so tests can check both cases.</para>
    /// <para>When to use: By tests, and through <see cref="For(ListenScope)"/>.</para>
    /// <para>Expected outcome: IPv4 loopback for this computer. For every network, the IPv6 any-address when IPv6 is supported (a listener on it must be set to dual mode, see <see cref="NeedsDualMode"/>) and the IPv4 any-address otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scope">How far to listen.</param>
    /// <param name="ipv6Supported">Whether the system supports IPv6.</param>
    /// <exception cref="ArgumentOutOfRangeException">The scope is not a known value.</exception>
    public static IPAddress For(ListenScope scope, bool ipv6Supported) => scope switch
    {
        ListenScope.ThisComputer => IPAddress.Loopback,
        ListenScope.EveryNetwork => ipv6Supported ? IPAddress.IPv6Any : IPAddress.Any,
        _ => throw new ArgumentOutOfRangeException(nameof(scope), scope, "Not a listen scope."),
    };

    /// <summary>Tells whether a listener on the address must accept IPv4 too.</summary>
    /// <remarks>
    /// <para>Purpose: A socket bound to the IPv6 any-address takes IPv4 clients only in dual mode.</para>
    /// <para>When to use: By <see cref="SocketListener"/> before it starts.</para>
    /// <para>Expected outcome: True for the IPv6 any-address.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The bind address.</param>
    public static bool NeedsDualMode(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        return address.Equals(IPAddress.IPv6Any);
    }
}
