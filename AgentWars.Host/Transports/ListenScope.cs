namespace AgentWars.Host.Transports;

/// <summary>How far a host listens.</summary>
/// <remarks>
/// <para>Purpose: Makes listening beyond this computer an explicit choice that a caller names, so no default opens a port to the network.</para>
/// <para>When to use: Passed to <see cref="SocketListener"/> and mapped to an address by <see cref="ListenAddresses"/>.</para>
/// <para>Expected outcome: <see cref="ThisComputer"/> is the value that every caller gets unless it asks for more.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ListenScope
{
    /// <summary>Only programs on this computer can connect.</summary>
    ThisComputer,

    /// <summary>Programs on other computers can connect too.</summary>
    EveryNetwork,
}
