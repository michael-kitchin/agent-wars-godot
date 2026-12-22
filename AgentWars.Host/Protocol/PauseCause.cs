namespace AgentWars.Host.Protocol;

/// <summary>Why a match is paused, or whom a battle waits for.</summary>
/// <remarks>
/// <para>Purpose: Lets a client choose the words of its banner without reading the seat list.</para>
/// <para>When to use: In <see cref="PauseUpdate"/>.</para>
/// <para>Expected outcome: Sent as text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PauseCause
{
    /// <summary>Nothing waits.</summary>
    None,

    /// <summary>The match or a battle waits for the named seats.</summary>
    WaitingForSeats,

    /// <summary>No human is connected, so the match waits for any player.</summary>
    NobodyConnected,
}
