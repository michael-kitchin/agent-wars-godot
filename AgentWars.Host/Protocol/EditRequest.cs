using AgentWars.Core.Edits;

namespace AgentWars.Host.Protocol;

/// <summary>Changes one thing in a seat's plan for the turn: a standing order, a build queue, a hire or a dismissal.</summary>
/// <remarks>
/// <para>Purpose: Lets a player edit the plan while the turn is open, with the answer to each edit before the next one.</para>
/// <para>When to use: While the seat is not Ready. A Ready seat withdraws first.</para>
/// <para>Expected outcome: The seat's new view, or a rejection with the reason text. A queue edit that applies in part gets both, the rejection first. Only a dismissal changes what other seats may see, so only it sends other seats a new view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn the edit is for.</param>
/// <param name="Edit">The edit.</param>
public sealed record EditRequest(int TurnNumber, SeatEdit Edit) : ClientMessage;
