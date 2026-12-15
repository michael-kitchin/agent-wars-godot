using System.Collections.Immutable;

namespace AgentWars.Host.Protocol;

/// <summary>The broadcasts and strategy notes of the AI commanders, for a human client.</summary>
/// <remarks>
/// <para>Purpose: Tells every human client what every AI commander has said. It is a message of its own and never part of a view, because commanders that the host plays get a view, and no AI side may read another side's strategy note.</para>
/// <para>When to use: Sent by the host to every client that holds a seat or observes, after each settled commander, and as a whole history to a client that has not had one.</para>
/// <para>Expected outcome: At most 100 lines and 250,000 characters in one update, oldest first. A line replaces an earlier one of the same side and turn. Nothing in it is a prompt, a reply, a memory or a key.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsRestart">True on the first part of a whole history: the client empties its list first.</param>
/// <param name="Lines">The lines.</param>
public sealed record CommanderWordsUpdate(bool IsRestart, ImmutableArray<CommanderWords> Lines) : HostMessage;
