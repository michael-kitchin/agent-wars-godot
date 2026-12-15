namespace AgentWars.Presentation.Commanders;

/// <summary>What a commander's card says it is doing.</summary>
/// <remarks>
/// <para>Purpose: The client's own copy of the host's commander states, so this project never references the host. It adds the built-in commander to the reference's five.</para>
/// <para>When to use: By <see cref="CommanderCard"/> and <see cref="CommandersModel"/>.</para>
/// <para>Expected outcome: One value for each state a card can show.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum CommanderPhase
{
    /// <summary>The built-in commander plays the seat, so the card has no clock and no cost.</summary>
    BuiltIn,

    /// <summary>A model leads the seat, but planning is off or the model has no key, so its standing orders run.</summary>
    StandingOrders,

    /// <summary>A consultation of the seat's model runs.</summary>
    Planning,

    /// <summary>The seat's orders are in.</summary>
    Ready,

    /// <summary>The model did not answer in time and its standing orders ran.</summary>
    TimedOut,

    /// <summary>The seat is knocked out.</summary>
    Out,
}
