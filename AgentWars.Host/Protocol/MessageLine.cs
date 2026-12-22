using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>One message that a client may read.</summary>
/// <remarks>
/// <para>Purpose: Carries who wrote it, to whom, what, and in which turn, and nothing that the reader may not know.</para>
/// <para>When to use: In <see cref="MessagesUpdate"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The side that wrote it.</param>
/// <param name="To">The side it is for, or null for Public.</param>
/// <param name="Text">The text.</param>
/// <param name="TurnNumber">The turn it was sent in.</param>
public sealed record MessageLine(SeatId From, SeatId? To, string Text, int TurnNumber)
{
    /// <summary>Tells whether the message was written during a tactical battle.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the chat and the reports mark such a message. It names no battle and no beat, because a client without sight of the hex must not learn them.</para>
    /// <para>When to use: Read by a client that gets the message itself.</para>
    /// <para>Expected outcome: False for a message of a turn, and for a line from a host that does not send it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool InBattle { get; init; }

    /// <summary>Tells whether the stand-in commander wrote the message for a side whose player was away.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the chat say so, because the other players should know that the player did not write the line.</para>
    /// <para>When to use: Read by a client that gets the message itself.</para>
    /// <para>Expected outcome: False for a message that a player or a commander wrote, and for a line from a host that does not send it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool FromStandIn { get; init; }
}
