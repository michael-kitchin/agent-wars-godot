namespace AgentWars.Host.Protocol;

/// <summary>Which countdown a clock message is about.</summary>
/// <remarks>
/// <para>Purpose: Lets a client show the turn clock, the beat clock of a battle or the clock of a battle offer apart.</para>
/// <para>When to use: In <see cref="ClockUpdate"/>, <see cref="SendNow"/> and <see cref="OrdersDropped"/>.</para>
/// <para>Expected outcome: Sent as text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ClockKind
{
    /// <summary>The time to plan a turn.</summary>
    Turn,

    /// <summary>The time to order a beat of a battle.</summary>
    Beat,

    /// <summary>The time to answer a battle offer.</summary>
    Offer,
}
