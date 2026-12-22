namespace AgentWars.Presentation.Players;

/// <summary>What the host may answer about a dropped player.</summary>
/// <remarks>
/// <para>Purpose: The presentation's own copy of the host's answers.</para>
/// <para>When to use: In a <see cref="DropOption"/>.</para>
/// <para>Expected outcome: Wait, standing orders or stand-in.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum DropAnswerKind
{
    /// <summary>Stay paused until the player returns.</summary>
    Wait,

    /// <summary>Play the seat's standing orders until the player returns.</summary>
    StandingOrders,

    /// <summary>Give the seat to the stand-in commander.</summary>
    StandIn,
}
