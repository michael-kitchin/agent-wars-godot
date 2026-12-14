using AgentWars.Core.Seats;

namespace AgentWars.Core.Diplomacy;

/// <summary>A message that is written but not sent.</summary>
/// <remarks>
/// <para>Purpose: Ports a staged row of <c>side_messages</c>. A player has one draft for each recipient and one for Public, and a new draft replaces the old one.</para>
/// <para>When to use: In <see cref="MatchDiplomacy.Drafts"/>.</para>
/// <para>Expected outcome: An immutable value. The draft has no number, because the whole table is written again each time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The sender.</param>
/// <param name="To">The recipient, or null for the Public channel.</param>
/// <param name="Text">The cleaned text.</param>
public sealed record MessageDraft(SeatId From, SeatId? To, string Text);
