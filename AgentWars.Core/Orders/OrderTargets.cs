using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Orders;

/// <summary>Finds the unit of an order and judges its target the way a seat or the host may.</summary>
/// <remarks>
/// <para>Purpose: Lets one rule serve both a seat, which may only use what its perspective shows, and the host, which reads the true state.</para>
/// <para>When to use: By <see cref="FireRules"/> and <see cref="AirRules"/>.</para>
/// <para>Expected outcome: Pure lookups. A null perspective means the true state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class OrderTargets
{
    /// <summary>Finds the unit of an order, and refuses one that is missing or not the seat's.</summary>
    /// <remarks>
    /// <para>Purpose: A missing unit and a unit of another seat get the same text, so a seat learns nothing about foreign units.</para>
    /// <para>When to use: First in every check that has a seat.</para>
    /// <para>Expected outcome: The unit, or null with the refusal set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that gave the order.</param>
    /// <param name="id">The unit.</param>
    /// <param name="refusal">The refusal when no unit is returned.</param>
    public static MatchUnit? Own(MatchState state, SeatId seat, UnitId id, out string? refusal)
    {
        MatchUnit? unit = state.Units.FirstOrDefault(candidate => candidate.Id == id);
        if (unit is null || unit.Owner != Owner.Of(seat))
        {
            refusal = OrderMessages.UnitNotFound(id);
            return null;
        }

        refusal = null;
        return unit;
    }

    /// <summary>Finds a unit for the host, whoever owns it.</summary>
    /// <remarks>
    /// <para>Purpose: The host checks an order again when it carries it out, for the owner of the unit.</para>
    /// <para>When to use: In the forms that read the true state.</para>
    /// <para>Expected outcome: The unit, or null with the refusal set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="id">The unit.</param>
    /// <param name="refusal">The refusal when no unit is returned.</param>
    public static MatchUnit? Any(MatchState state, UnitId id, out string? refusal)
    {
        MatchUnit? unit = state.Units.FirstOrDefault(candidate => candidate.Id == id);
        refusal = unit is null ? OrderMessages.UnitNotFound(id) : null;
        return unit;
    }

    /// <summary>Tells whether an enemy unit stands in a hex, as far as the viewer can say.</summary>
    /// <remarks>
    /// <para>Purpose: A seat is told that a hex is empty only when the hex is in sight.</para>
    /// <para>When to use: By the checks of ranged attacks and strikes at units.</para>
    /// <para>Expected outcome: True when the hex holds an enemy unit, or when the viewer cannot see the hex and so cannot refuse.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="view">The seat's perspective, or null for the true state.</param>
    /// <param name="owner">The owner of the attacking unit.</param>
    /// <param name="cell">The target hex.</param>
    public static bool EnemyUnitsOrUnseen(MatchState state, SeatPerspective? view, Owner owner, HexCell cell)
    {
        if (view is not null && !view.Visible.Contains(cell))
        {
            return true;
        }

        return (view?.Units ?? state.Units).Any(unit => unit.Cell == cell && unit.Owner != owner);
    }

    /// <summary>Tells whether the hex is held by another owner and has fortified cells, as far as the viewer can say.</summary>
    /// <remarks>
    /// <para>Purpose: A ranged attack may go at an enemy fortification with no unit in it.</para>
    /// <para>When to use: By the check of ranged attacks.</para>
    /// <para>Expected outcome: True for an enemy fortified hex. A hex whose fortifications the viewer does not know counts as not fortified.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="view">The seat's perspective, or null for the true state.</param>
    /// <param name="owner">The owner of the attacking unit.</param>
    /// <param name="cell">The target hex.</param>
    public static bool EnemyFortified(MatchState state, SeatPerspective? view, Owner owner, HexCell cell)
    {
        if (view is not null && !view.KnowsFortifications(cell))
        {
            return false;
        }

        return state.Control.TryGetValue(cell, out Owner controller)
            && controller != owner
            && state.FortifiedCells.TryGetValue(cell, out var fortified)
            && fortified.Count > 0;
    }

    /// <summary>Gives the infrastructure counts of a hex that the viewer may know.</summary>
    /// <remarks>
    /// <para>Purpose: The true counts for the host, and for a seat only what it knows.</para>
    /// <para>When to use: By the checks of strikes and ferries.</para>
    /// <para>Expected outcome: Three counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="view">The seat's perspective, or null for the true state.</param>
    /// <param name="cell">The hex.</param>
    public static HexInfrastructure Counts(GameMap map, MatchState state, SeatPerspective? view, HexCell cell) =>
        view is null ? state.Infrastructure.GetValueOrDefault(cell) : view.KnownInfrastructure(map, cell);

    /// <summary>Tells whether an air unit's base is an intact airport.</summary>
    /// <remarks>
    /// <para>Purpose: A strike or drop starts from an airport that is not on a Neutral border hex.</para>
    /// <para>When to use: By the checks of strikes and drops. A seat knows its own unit's hex, so the true count is used.</para>
    /// <para>Expected outcome: True when the base has an airport and is not a border hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="unit">The air unit.</param>
    public static bool IntactBase(GameMap map, MatchState state, MatchUnit unit) =>
        !(map.Hexes.TryGetValue(unit.Cell, out StrategicHex? hex) && hex.Role == HexRole.NeutralBorder)
        && state.Infrastructure.GetValueOrDefault(unit.Cell).Airports > 0;
}
