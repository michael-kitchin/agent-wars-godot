using System.Text.Json.Nodes;

namespace AgentWars.Core.Replies;

/// <summary>One event subscription that the model asked for.</summary>
/// <remarks>
/// <para>Purpose: Ports the callback rows that <c>normalizeCallbacks</c> returns: an event in the vocabulary and its parameters.</para>
/// <para>When to use: Read from <see cref="ParsedReply.Callbacks"/>.</para>
/// <para>Expected outcome: A known event and a parameter object.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Event">The event name.</param>
/// <param name="Params">The parameters. A hex of an infrastructure event is the cell's text.</param>
public sealed record ParsedCallback(string Event, JsonObject Params);
