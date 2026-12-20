using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace AgentWars.Core.Network;

/// <summary>A host name or address with a port, as a player types it.</summary>
/// <remarks>
/// <para>Purpose: Reads what a player typed into the join screen or an option once, and refuses anything else, so no odd text reaches the socket code.</para>
/// <para>When to use: By the join screen and the console's join mode.</para>
/// <para>Expected outcome: A name or IPv4 address, or an IPv6 address in brackets, with an optional port.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Host">The name or address, without brackets.</param>
/// <param name="Port">The port, from 1 to 65535.</param>
public readonly record struct HostAddress(string Host, int Port)
{
    /// <summary>The port of a host that names none.</summary>
    /// <remarks>
    /// <para>Purpose: One value for the console, the settings file and the screens, so that a joiner and a host agree without a typed port.</para>
    /// <para>When to use: As the default of every port field and of <see cref="TryParse"/>.</para>
    /// <para>Expected outcome: 47800.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int DefaultPort = 47800;

    /// <summary>The longest text that is read.</summary>
    /// <remarks>
    /// <para>Purpose: Bounds the work on text that a player pasted. A host name is at most 253 characters, and a port and brackets fit in the rest.</para>
    /// <para>When to use: By <see cref="TryParse"/>.</para>
    /// <para>Expected outcome: 255.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxTextLength = 255;

    /// <summary>The longest part of a host name between two dots.</summary>
    private const int MaxLabelLength = 63;

    /// <summary>Reads a host name or address with an optional port.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts <c>name</c>, <c>name:port</c>, <c>1.2.3.4</c>, <c>1.2.3.4:port</c>, <c>[::1]</c> and <c>[::1]:port</c>, and refuses an empty text, a text over <see cref="MaxTextLength"/>, an IPv6 address without brackets, a bad port, and a name with characters outside letters, digits, hyphens and dots.</para>
    /// <para>When to use: Once for each text the player enters.</para>
    /// <para>Expected outcome: True with the address, or false with a default value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The typed text.</param>
    /// <param name="defaultPort">The port to use when the text names none.</param>
    /// <param name="address">The result.</param>
    public static bool TryParse(string? text, int defaultPort, out HostAddress address)
    {
        address = default;
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxTextLength || defaultPort is < 1 or > 65535)
        {
            return false;
        }

        string trimmed = text.Trim();
        string host;
        string? portText = null;
        if (trimmed.StartsWith('['))
        {
            int close = trimmed.IndexOf(']', StringComparison.Ordinal);
            if (close < 0)
            {
                return false;
            }

            host = trimmed[1..close];
            string rest = trimmed[(close + 1)..];
            if (rest.Length > 0 && !rest.StartsWith(':'))
            {
                return false;
            }

            portText = rest.Length > 0 ? rest[1..] : null;
            if (host.Contains('%', StringComparison.Ordinal) || !IPAddress.TryParse(host, out IPAddress? v6) || v6.AddressFamily != AddressFamily.InterNetworkV6)
            {
                return false;
            }
        }
        else
        {
            int colon = trimmed.IndexOf(':', StringComparison.Ordinal);
            if (colon != trimmed.LastIndexOf(':'))
            {
                return false;
            }

            host = colon < 0 ? trimmed : trimmed[..colon];
            portText = colon < 0 ? null : trimmed[(colon + 1)..];
            if (!IsNameOrIPv4(host))
            {
                return false;
            }
        }

        int port = defaultPort;
        if (portText is not null && (!int.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out port) || port is < 1 or > 65535))
        {
            return false;
        }

        address = new HostAddress(host, port);
        return true;
    }

    /// <summary>Tells whether the text is a valid host name or IPv4 address.</summary>
    /// <remarks>
    /// <para>Purpose: A text of digits and dots must be a real IPv4 address, or it is refused, so <c>1.2.3</c> is not taken for a name.</para>
    /// <para>When to use: By <see cref="TryParse"/>.</para>
    /// <para>Expected outcome: True for a name of labels with letters, digits and hyphens, or a dotted IPv4 address.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="host">The host part.</param>
    private static bool IsNameOrIPv4(string host)
    {
        if (host.Length == 0)
        {
            return false;
        }

        if (host.All(character => character is >= '0' and <= '9' or '.'))
        {
            return host.Count(character => character == '.') == 3 && IPAddress.TryParse(host, out IPAddress? v4) && v4.AddressFamily == AddressFamily.InterNetwork;
        }

        foreach (string label in host.Split('.'))
        {
            if (label.Length is 0 or > MaxLabelLength || label.StartsWith('-') || label.EndsWith('-') || !label.All(character => character is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-'))
            {
                return false;
            }
        }

        return true;
    }
}
