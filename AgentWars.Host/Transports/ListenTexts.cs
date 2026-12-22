using System.Globalization;
using System.Net.Sockets;

namespace AgentWars.Host.Transports;

/// <summary>The sentences for a listener that could not be opened.</summary>
/// <remarks>
/// <para>Purpose: One sentence for a player or an operator, in place of a socket exception with its stack and its quoted address. The console and the client's door dialog use the same words.</para>
/// <para>When to use: When opening a listener failed with a <see cref="SocketException"/>.</para>
/// <para>Expected outcome: A sentence that names the port and what to do, and no address. The sentence of a busy port is the same text as <c>OpenToPlayersModel.PortBusy</c> in the presentation project, which this project cannot reference, so a change to one is made to the other.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ListenTexts
{
    /// <summary>Says why a listener could not be opened.</summary>
    /// <remarks>
    /// <para>Purpose: Names the two causes that a person can mend, and the error code of any other.</para>
    /// <para>When to use: In the catch of the code that opened the listener.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="error">The socket error.</param>
    /// <param name="port">The port that was asked for.</param>
    public static string For(SocketError error, int port) => error switch
    {
        SocketError.AddressAlreadyInUse => string.Create(CultureInfo.InvariantCulture, $"Port {port} is already in use on this computer. Choose another port."),
        SocketError.AccessDenied => string.Create(CultureInfo.InvariantCulture, $"This computer does not let the host listen on port {port}. Choose another port."),
        _ => string.Create(CultureInfo.InvariantCulture, $"The host could not listen on port {port} ({error})."),
    };
}
