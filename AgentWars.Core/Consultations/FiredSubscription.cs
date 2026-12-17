using System.Text.Json.Nodes;
using AgentWars.Core.Units;

namespace AgentWars.Core.Consultations;

/// <summary>An event a commander subscribed to that has happened.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's fired subscription results.</para>
/// <para>When to use: Returned by <see cref="ConsultEvents.Evaluate"/>.</para>
/// <para>Expected outcome: The event, its parameters as the commander gave them (with the matched facts added for infrastructure) and the unit it is about, if any.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Event">The event name.</param>
/// <param name="Parameters">The parameters.</param>
/// <param name="Unit">The unit the event names, if any.</param>
public sealed record FiredSubscription(string Event, JsonObject Parameters, UnitId? Unit = null)
{
    /// <summary>Gets the sub-unit the event names, in a battle.</summary>
    /// <remarks>Null outside a battle, and when the event names no sub-unit.</remarks>
    public Battles.SubUnitId? SubUnit { get; init; }
}
