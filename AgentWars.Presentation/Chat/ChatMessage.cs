using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Chat;

/// <summary>One message line as the chat panel reads it.</summary>
/// <remarks>
/// <para>Purpose: The Presentation copy of the host's message line, because this project references only the core and cannot see the host's type.</para>
/// <para>When to use: Built by the Godot class that takes the host's updates, and fed to <see cref="ChatPanelState.Take"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The sender.</param>
/// <param name="To">The recipient, or null for Public.</param>
/// <param name="Text">The cleaned text, as the host sent it.</param>
/// <param name="TurnNumber">The turn in which the line was delivered.</param>
public sealed record ChatMessage(SeatId From, SeatId? To, string Text, int TurnNumber)
{
    /// <summary>Tells whether the line was written during a tactical battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference marks such a line in the history.</para>
    /// <para>When to use: Read by <see cref="ChatPanelState"/> when it makes a row.</para>
    /// <para>Expected outcome: False for a line of a turn, and for a staged line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool InBattle { get; init; }

    /// <summary>Tells whether the stand-in commander wrote the line for a side whose player was away.</summary>
    /// <remarks>
    /// <para>Purpose: The history names the sender with a mark, so the player is not blamed for the line.</para>
    /// <para>When to use: Read by <see cref="ChatPanelState"/> when it makes a row.</para>
    /// <para>Expected outcome: False for a line that a player or a commander wrote.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool FromStandIn { get; init; }
}

/// <summary>A message line with its place in the order of delivery.</summary>
/// <remarks>
/// <para>Purpose: The port's lines carry no ID, so the order of arrival stands in for the reference's message ID.</para>
/// <para>When to use: In <see cref="ChatThread.Lines"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Order">The position in the order of delivery, from 0.</param>
/// <param name="Message">The line.</param>
public sealed record ChatLine(int Order, ChatMessage Message);
