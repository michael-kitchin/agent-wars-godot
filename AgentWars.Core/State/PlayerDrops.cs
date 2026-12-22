namespace AgentWars.Core.State;

/// <summary>What the host does when a human player drops out of a running match.</summary>
/// <remarks>
/// <para>Purpose: Keeps the choice of the match's options between letting the seat follow its standing orders and asking the person in charge.</para>
/// <para>When to use: In <see cref="HumanSettings.PlayerDrops"/>.</para>
/// <para>Expected outcome: <see cref="StandingOrders"/> for a match that names none, which is how a seat without a player always played.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PlayerDrops
{
    /// <summary>The seat follows its standing orders until its player returns.</summary>
    StandingOrders = 0,

    /// <summary>The match pauses with a question, and the person in charge answers.</summary>
    AskHost = 1,
}
