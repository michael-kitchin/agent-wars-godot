namespace AgentWars.Core.Memories;

/// <summary>One event that a commander asked to be consulted about.</summary>
/// <remarks>
/// <para>Purpose: An event-driven commander is consulted when a subscribed event happens, not only when an override fires.</para>
/// <para>When to use: By the callback tools, the event rules and the match file.</para>
/// <para>Expected outcome: The event type, its parameters as stored text, and the turn it was subscribed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="EventType">The name of the event, such as <c>unit_destroyed</c>.</param>
/// <param name="Parameters">The parameters as JSON text, kept exactly as the commander sent them.</param>
/// <param name="SubscribedTurn">The turn on which the commander subscribed.</param>
public sealed record CallbackSubscription(string EventType, string Parameters, int SubscribedTurn);
