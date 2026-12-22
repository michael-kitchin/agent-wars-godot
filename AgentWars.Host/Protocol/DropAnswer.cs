namespace AgentWars.Host.Protocol;

/// <summary>What the person in control chooses for a player who dropped.</summary>
/// <remarks>
/// <para>Purpose: Names the three answers to the question that Pause and ask the host raises, and the answer that a paused battle waits for.</para>
/// <para>When to use: In <see cref="AnswerDropRequest"/>.</para>
/// <para>Expected outcome: Sent as text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum DropAnswer
{
    /// <summary>Wait for the player. The match stays paused until the player returns or the answer changes.</summary>
    Wait,

    /// <summary>Play the seat's standing orders until the player returns.</summary>
    StandingOrders,

    /// <summary>Hand the seat to the stand-in commander until the player returns.</summary>
    StandIn,
}
