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
    /// <summary>The air unit that flew the mission.</summary>
    /// <remarks>
    /// <para>Purpose: Names the aircraft whose flight the playback draws.</para>
    /// <para>When to use: Set by <see cref="AirStrikes"/> and <see cref="AirDrops"/> when they add the flight to the combat ledger; read by <see cref="Turns.TurnPlaybacks"/>, which shows it to a seat only when the seat owns the flight or saw its airport before the turn.</para>
    /// <para>Expected outcome: The id of the striker or of the drop carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitId Unit { get; init; }

    /// <summary>The side that flew the mission.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the playback whether the viewing seat flew the mission, which shows it the whole flight.</para>
    /// <para>When to use: Set by <see cref="AirStrikes"/> and <see cref="AirDrops"/> when they add the flight to the combat ledger; read by <see cref="Turns.TurnPlaybacks"/>, which hides it from a seat that saw neither the flight nor its airport.</para>
    /// <para>Expected outcome: The air unit's owner when it took off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Owner Owner { get; init; }

    /// <summary>The airport hex that the air unit took off from.</summary>
    /// <remarks>
    /// <para>Purpose: Is the start of the flight's arc in the playback.</para>
    /// <para>When to use: Set by <see cref="AirStrikes"/> and <see cref="AirDrops"/> when they add the flight to the combat ledger; read by <see cref="Turns.TurnPlaybacks"/>, which hides it from a seat that did not see the hex before the turn.</para>
    /// <para>Expected outcome: The air unit's hex before the flight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell From { get; init; }

    /// <summary>The target hex of the flight.</summary>
    /// <remarks>
    /// <para>Purpose: Is the end of the flight's arc, and decides whether a seat that does not own the flight sees it.</para>
    /// <para>When to use: Set by <see cref="AirStrikes"/> and <see cref="AirDrops"/> when they add the flight to the combat ledger; read by <see cref="Turns.TurnPlaybacks"/>.</para>
    /// <para>Expected outcome: The strike target or the drop hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell To { get; init; }

    /// <summary>Whether the air unit is still alive after the mission and flies home.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the playback to draw the return leg or the loss of the aircraft.</para>
    /// <para>When to use: Set by <see cref="AirStrikes"/> and <see cref="AirDrops"/> when they add the flight to the combat ledger; read by <see cref="Turns.TurnPlaybacks"/>.</para>
    /// <para>Expected outcome: True when the aircraft survived; false when it was shot down.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Returns { get; init; }

    /// <summary>The infantry that the flight landed on the target hex.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the playback put the dropped infantry on the target.</para>
    /// <para>When to use: Set by <see cref="AirStrikes"/> and <see cref="AirDrops"/> when they add the flight to the combat ledger; read by <see cref="Turns.TurnPlaybacks"/>, which shows another seat only the landed units that it sees there after the turn.</para>
    /// <para>Expected outcome: The ids of the landed infantry; empty for a strike and for a drop whose carrier was shot down.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<UnitId> Landed { get; init; }

    /// <summary>The index of the striker's attack die in the turn's air dice.</summary>
    /// <remarks>
    /// <para>Purpose: Ties a strike to its die, so that the playback shows the die only to a seat that may know who struck.</para>
    /// <para>When to use: Set by <see cref="AirStrikes"/>; read by <see cref="Turns.TurnPlaybacks"/>, which shows the die when the seat owns the flight or saw its airport.</para>
    /// <para>Expected outcome: A zero-based index; null for a drop. The die names the striker's owner but carries only the target's hex.</para>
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
