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
internal sealed record FlightRecord
{
    /// <summary>The air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the air unit.</para>
    /// <para>When to use: Set it when a <see cref="FlightRecord"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitId Unit { get; init; }

    /// <summary>Its owner.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies its owner.</para>
    /// <para>When to use: Set it when a <see cref="FlightRecord"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner Owner { get; init; }

    /// <summary>The airport it left.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the airport it left.</para>
    /// <para>When to use: Set it when a <see cref="FlightRecord"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell From { get; init; }

    /// <summary>The target hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the target hex.</para>
    /// <para>When to use: Set it when a <see cref="FlightRecord"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell To { get; init; }

    /// <summary>Whether the air unit is still alive and flew home.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the air unit is still alive and flew home.</para>
    /// <para>When to use: Set it when a <see cref="FlightRecord"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Returns { get; init; }

    /// <summary>The infantry that landed, which is empty for a strike.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the infantry that landed, which is empty for a strike.</para>
    /// <para>When to use: Set it when a <see cref="FlightRecord"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitId> Landed { get; init; }

    /// <summary>The index in the air dice of the striker's attack die, or null for a drop. The die names the striker's owner but carries only the target's hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the index in the air dice of the striker's attack die, or null for a drop. The die names the striker's owner but carries only the target's hex.</para>
    /// <para>When to use: Set it when a <see cref="FlightRecord"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int? AttackDie { get; init; }

    /// <summary>The units that were aboard when the air unit took off.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that boarded this turn is aboard in no view from before the turn, so the playback needs to be told who rode along.</para>
    /// <para>When to use: By the playback builder, which sends it only to the owner and to observers of every side.</para>
    /// <para>Expected outcome: The passengers, whether they landed, came home or were lost. Empty for an empty air unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitId> Aboard { get; init; } = [];
}
