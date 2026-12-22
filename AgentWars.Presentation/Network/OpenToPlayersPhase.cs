namespace AgentWars.Presentation.Network;

/// <summary>Whether the host's door is open.</summary>
/// <remarks>
/// <para>Purpose: Lets the Open to players dialog show the right button and sentence.</para>
/// <para>When to use: In an <see cref="OpenToPlayersInput"/>.</para>
/// <para>Expected outcome: One value for each state of the listener.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum OpenToPlayersPhase
{
    /// <summary>No listener is open. Nobody can join or come back.</summary>
    Closed,

    /// <summary>The listener is being opened.</summary>
    Opening,

    /// <summary>The listener is open.</summary>
    Open,

    /// <summary>Opening failed because the port is in use.</summary>
    PortBusy,

    /// <summary>Opening failed for another reason, which the input names.</summary>
    Failed,
}
