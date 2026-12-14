using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>One air flight, recorded for the playback and for a commander's loss notes.</summary>
/// <remarks>
/// <para>Purpose: A strike or a drop leaves no trace in the state, so the playback needs the flight written down: who flew where, whether the unit came home and which infantry landed.</para>
/// <para>When to use: In the combat ledger, filled by <see cref="AirStrikes"/> and <see cref="AirDrops"/>.</para>
/// <para>Expected outcome: An immutable value. It reads results and draws no random number.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The air unit.</param>
/// <param name="Owner">Its owner.</param>
/// <param name="From">The airport it left.</param>
/// <param name="To">The target hex.</param>
/// <param name="Returns">Whether the air unit is still alive and flew home.</param>
/// <param name="Landed">The infantry that landed, which is empty for a strike.</param>
/// <param name="AttackDie">The index in the air dice of the striker's attack die, or null for a drop. The die names the striker's owner but carries only the target's hex.</param>
internal sealed record FlightRecord(UnitId Unit, Owner Owner, HexCell From, HexCell To, bool Returns, ImmutableArray<UnitId> Landed, int? AttackDie)
{
    /// <summary>The units that were aboard when the air unit took off.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that boarded this turn is aboard in no view from before the turn, so the playback needs to be told who rode along.</para>
    /// <para>When to use: By the playback builder, which sends it only to the owner and to observers of every side.</para>
    /// <para>Expected outcome: The passengers, whether they landed, came home or were lost. Empty for an empty air unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitId> Aboard { get; init; } = [];
}
