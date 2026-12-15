namespace AgentWars.Host.Commanders;

/// <summary>Where an AI side's commander stands in this turn.</summary>
/// <remarks>
/// <para>Purpose: The Command tab shows one of these for each AI side.</para>
/// <para>When to use: Read from <see cref="CommanderStatus"/>.</para>
/// <para>Expected outcome: Exactly one state for each AI seat at any time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum CommanderState
{
    /// <summary>The model is talking or planning. The status holds the time it started.</summary>
    Planning,

    /// <summary>The model's plan, or its answer that it had nothing to change, is committed.</summary>
    Ready,

    /// <summary>The model ran out of time. The status holds the turn and the time it waited.</summary>
    TimedOut,

    /// <summary>The side is out of the match.</summary>
    Out,

    /// <summary>The seat's standing orders play, because planning is off or the commander was stopped.</summary>
    StandingOrders,

    /// <summary>The built-in commander plays the seat.</summary>
    BuiltIn,
}
