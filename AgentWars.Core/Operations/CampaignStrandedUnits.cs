using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Finds the ground units that a campaign cannot reach by land.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>campaignStrandedUnits.ts</c>: whether a campaign lift may launch, which units it may carry, and whether raids must leave room for it.</para>
/// <para>When to use: When a campaign lift is launched and when sea candidates are listed.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignStrandedUnits
{
    /// <summary>Tells why a campaign's lift may not launch.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignLiftObjectiveBlock</c>: an engine target held by a pact partner, or a lift cancelled less than <see cref="CampaignSeaConstants.LiftCancelCooldownTurns"/> turns ago.</para>
    /// <para>When to use: Before a lift is built.</para>
    /// <para>Expected outcome: The reason, or null when the lift may go on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    /// <param name="objective">The stored campaign.</param>
    public static string? ObjectiveBlock(CommanderView view, Campaign objective)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(objective);
        SeatId? holder = CampaignObjectiveFlow.KnownCitiesFor(view, CampaignPactPartners.PartnersOf(view.State, view.Seat)).FirstOrDefault(city => city.Cell == objective.Target)?.Owner;
        if (objective.Source == CampaignSource.Engine && CampaignPactPartners.HeldByPartner(view.State, view.Seat, holder))
        {
            return "engine target held by a pact partner";
        }

        return objective.LiftCancelledTurn is { } cancelled && view.State.TurnNumber - cancelled < CampaignSeaConstants.LiftCancelCooldownTurns
            ? "cancelled lift cooldown"
            : null;
    }

    /// <summary>Lists the ground units that cannot walk to a campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignStrandedUnitIds</c>: free, unprotected ground units of the seat that stand outside the land reach of the campaign's waypoint.</para>
    /// <para>When to use: When a campaign lift picks its units.</para>
    /// <para>Expected outcome: The ids.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="units">The units that count, as the caller's terrain holds them.</param>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="objective">The stored campaign.</param>
    /// <param name="active">The operations that run now.</param>
    /// <param name="protectedUnitIds">The units a lift must leave alone.</param>
    public static IReadOnlySet<UnitId> StrandedUnitIds(GameMap map, IEnumerable<MatchUnit> units, SeatId seat, Campaign objective, ImmutableArray<Operation> active, IReadOnlySet<UnitId> protectedUnitIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(objective);
        ArgumentNullException.ThrowIfNull(protectedUnitIds);
        Dictionary<Geometry.HexCell, int> fromWaypoint = CampaignLand.Steps(map, [CampaignRules.Waypoint(objective)], CampaignRules.ReachLimitSteps);
        HashSet<UnitId> busy = [.. active.SelectMany(operation => operation.Units.Concat(operation.Carriers))];
        return units
            .Where(unit => unit.Owner.Seat == seat && LiftRules.IsGround(unit.Type) && unit.Carrier is null && !busy.Contains(unit.Id)
                && !protectedUnitIds.Contains(unit.Id) && !fromWaypoint.ContainsKey(unit.Cell))
            .Select(unit => unit.Id)
            .ToHashSet();
    }

    /// <summary>Tells whether raids must leave room for a campaign lift.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>campaignLiftReserveApplies</c>: the seat has a campaign whose lift is not blocked, and at least <see cref="OperationRules.MinGroundUnits"/> stranded units.</para>
    /// <para>When to use: When sea candidates are listed.</para>
    /// <para>Expected outcome: True when raids are held to part of the lift share.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    /// <param name="units">The units that count.</param>
    /// <param name="active">The operations that run now.</param>
    /// <param name="protectedUnitIds">The units a lift must leave alone.</param>
    public static bool ReserveApplies(CommanderView view, IEnumerable<MatchUnit> units, ImmutableArray<Operation> active, IReadOnlySet<UnitId> protectedUnitIds)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (view.State.Seats.First(candidate => candidate.Id == view.Seat).Memory.Campaign is not { } objective || ObjectiveBlock(view, objective) is not null)
        {
            return false;
        }

        return StrandedUnitIds(view.Map, units, view.Seat, objective, active, protectedUnitIds).Count >= OperationRules.MinGroundUnits;
    }
}
