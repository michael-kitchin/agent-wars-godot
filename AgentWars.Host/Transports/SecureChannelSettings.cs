using System.Security.Authentication;

namespace AgentWars.Host.Transports;

/// <summary>The fixed values of the encrypted connection.</summary>
/// <remarks>
/// <para>Purpose: Keeps every number and name of the handshake in one place, so a reader can see what the protocol fixes and why.</para>
/// <para>When to use: Read by <see cref="HostCertificate"/>, <see cref="SecureChannel"/> and the code that accepts connections.</para>
/// <para>Expected outcome: The same values on both sides of a connection.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SecureChannelSettings
{
    /// <summary>The protocol versions that both sides accept.</summary>
    /// <remarks>
    /// <para>Purpose: Windows 10 offers TLS 1.2 and Linux offers 1.3, so both are named, and nothing older is.</para>
    /// <para>When to use: In the options of each handshake.</para>
    /// <para>Expected outcome: TLS 1.2 and TLS 1.3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const SslProtocols Protocols = SslProtocols.Tls12 | SslProtocols.Tls13;

    /// <summary>The subject of the certificate that a host makes.</summary>
    /// <remarks>
    /// <para>Purpose: Names the program and nothing about the computer or the person.</para>
    /// <para>When to use: When the certificate is made.</para>
    /// <para>Expected outcome: <c>CN=agent-wars</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CertificateSubject = "CN=agent-wars";

    /// <summary>The server name that a client puts in its handshake.</summary>
    /// <remarks>
    /// <para>Purpose: Sends a fixed name, so the host name or address that the player typed never leaves the computer in the handshake.</para>
    /// <para>When to use: As the target host of every client handshake.</para>
    /// <para>Expected outcome: <c>agent-wars</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TargetHost = "agent-wars";

    /// <summary>How long a handshake may take.</summary>
    /// <remarks>
    /// <para>Purpose: Ends a handshake that a silent or slow peer holds open. The sign-in shares this time with it once the sign-in exists.</para>
    /// <para>When to use: As the limit of each handshake.</para>
    /// <para>Expected outcome: Ten seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan HandshakeTimeout = TimeSpan.FromSeconds(10);

    /// <summary>How long a certificate is valid before the day it is made.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a client whose clock runs a little behind accept the certificate.</para>
    /// <para>When to use: When the certificate is made.</para>
    /// <para>Expected outcome: One day.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan CertificateBackdate = TimeSpan.FromDays(1);

    /// <summary>How long a certificate is valid after the day it is made.</summary>
    /// <remarks>
    /// <para>Purpose: A host never runs for ten years, and the certificate is made for each run, so this only has to be longer than any run.</para>
    /// <para>When to use: When the certificate is made.</para>
    /// <para>Expected outcome: About ten years.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan CertificateLifetime = TimeSpan.FromDays(3650);

    /// <summary>How many handshakes a host runs at once.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps connections that have not finished a handshake from using up the host.</para>
    /// <para>When to use: By the code that accepts connections.</para>
    /// <para>Expected outcome: Eight. A connection beyond that is closed at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxHandshakes = 8;

    /// <summary>How many handshakes run at once from one address.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one stranger who opens silent connections from using all <see cref="MaxHandshakes"/> places.</para>
    /// <para>When to use: By the code that accepts connections.</para>
    /// <para>Expected outcome: Four. Another connection of the same address is closed at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxHandshakesPerAddress = 4;
}
