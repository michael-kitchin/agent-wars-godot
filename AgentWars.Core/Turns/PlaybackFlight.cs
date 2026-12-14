using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>One air flight that a seat may watch.</summary>
/// <remarks>
/// <para>Purpose: Draws an air strike or an air drop out and, when the unit survives, back.</para>
/// <para>When to use: In <see cref="TurnPlayback.Flights"/>.</para>
/// <para>Expected outcome: An immutable value. A flight from a hex this seat did not see before the turn has no origin, unit or owner.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The air unit, or null when hidden.</param>
/// <param name="Owner">Its owner, or null when hidden.</param>
/// <param name="From">The airport it left, or null when hidden.</param>
/// <param name="To">The target hex.</param>
/// <param name="Returns">Whether the air unit flew home.</param>
/// <param name="Landed">The infantry that landed on the target, limited to those this seat may know.</param>
public sealed record PlaybackFlight(UnitId? Unit, Owner? Owner, HexCell? From, HexCell To, bool Returns, ImmutableArray<UnitId> Landed)
{
    /// <summary>The units that rode on the air unit when it took off.</summary>
    /// <remarks>
    /// <para>Purpose: A passenger is not drawn at the airport while its carrier is away, also when it boarded this turn.</para>
    /// <para>When to use: By the timeline.</para>
    /// <para>Expected outcome: The passengers of the seat's own flight, or of every flight for an observer of every side. Always empty for another side's flight, because no view tells a seat who is aboard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitId> Aboard { get; init; } = [];
}
