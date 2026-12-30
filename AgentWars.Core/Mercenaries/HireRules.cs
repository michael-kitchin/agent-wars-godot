using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Mercenaries;

/// <summary>Decides what a seat may hire in a hex.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's hex evaluation. When an order is placed it checks against the seat's perspective, so a refusal never depends on a hidden unit or fortification. When the turn resolves it checks against the full state.</para>
/// <para>When to use: By hire orders and by hire filling.</para>
/// <para>Expected outcome: A <see cref="HexHire"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HireRules
{
    /// <summary>Evaluates one hex for one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Closes the hex for a seat that is out, an unexplored hex (perspective only) and another active seat's home. Then raising closes for another side's units, for another side's fortifications, and when no type fits the capacity. Neutral units are rehire candidates unless another side's fortifications hold the hex.</para>
    /// <para>When to use: Before placing an order, and for each order when the turn resolves.</para>
    /// <para>Expected outcome: The evaluation, or null when the hex is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that hires.</param>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="view">The seat's perspective when an order is placed, or null to check against the full state.</param>
    public static HexHire? Evaluate(GameMap map, MatchState state, SeatId seat, HexCell hex, SeatPerspective? view)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Evaluating the hire options of {0} in {1}", seat, hex);
        if (!map.Hexes.TryGetValue(hex, out StrategicHex? strategic))
        {
            return null;
        }

        HexInfrastructure infra = state.Infrastructure.GetValueOrDefault(hex);
        bool border = strategic.Role == HexRole.NeutralBorder;
        int capacity = MercenaryPrices.RaiseCapacity(state.Settings, infra.UrbanCells, border);
        string? blocked = BlockedReason(state, seat, hex, view);
        if (blocked is not null)
        {
            return new HexHire(blocked, null, capacity, [], []);
        }

        MapRules rules = map.Profile.Rules;
        bool techOn = state.Settings.Bonuses.Tech != BonusLevel.Off;
        bool hexAdvanced = techOn && TechRules.IsAdvanced(map, hex);
        ImmutableArray<RaiseOption> options =
        [
            .. BuildRules.AvailableItems(map, state, hex)
                .Select(BuildRules.UnitTypeOf)
                .OfType<UnitType>()
                .Where(type => MercenaryPrices.IsHireable(type) && BuildRules.UnitCost(rules, state.Settings, type) <= capacity)
                .Select(type => new RaiseOption(type, BuildRules.UnitCost(rules, state.Settings, type), MercenaryPrices.Fee(HireKind.Raise, MercenaryPrices.Upkeep(state.Settings, type, hexAdvanced)), MercenaryPrices.Upkeep(state.Settings, type, hexAdvanced))),
        ];
        IEnumerable<MatchUnit> here = (view?.Units ?? state.Units).Where(unit => unit.Cell == hex);
        int fortified = view is null || view.KnowsFortifications(hex) ? Fortifications.FortifiedCount(state, hex) : 0;
        bool fortifiedByOther = fortified > 0 && state.Control.GetValueOrDefault(hex) != Owner.Of(seat);
        string? raiseBlocked = here.Any(unit => unit.Owner != Owner.Of(seat)) ? HireMessages.Occupied
            : fortifiedByOther ? HireMessages.Fortified
            : options.IsEmpty ? HireMessages.NoCapacity
            : null;
        ImmutableArray<RehireCandidate> rehires = fortifiedByOther
            ? []
            : [.. here.Where(unit => unit.Owner == Owner.Neutral && MercenaryPrices.IsHireable(unit.Type) && (view is not null || !IsLoadedOrCargo(state, unit)))
                .Select(unit => RehireOf(state.Settings, unit, techOn && TechRules.IsAdvanced(map, unit.Origin.StrategicCell)))];
        return new HexHire(null, raiseBlocked, capacity, raiseBlocked is null ? options : [], rehires);
    }

    /// <summary>Tells whether a unit is aboard a carrier or has cargo aboard.</summary>
    /// <remarks>
    /// <para>Purpose: The reference refuses to rehire such a unit. A seat cannot see who is aboard, so only a check of the full state uses it, and a seat's order is accepted and refunded in full.</para>
    /// <para>When to use: By <see cref="Evaluate"/> when it has no view.</para>
    /// <para>Expected outcome: True for a passenger or a carrier with cargo.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="unit">The Neutral unit.</param>
    private static bool IsLoadedOrCargo(MatchState state, MatchUnit unit) => unit.Carrier is not null || state.Units.Any(candidate => candidate.Carrier == unit.Id);

    /// <summary>Makes the rehire entry of a Neutral unit.</summary>
    /// <remarks>
    /// <para>Purpose: A rehire fee and upkeep follow the tech of the unit's birth hex.</para>
    /// <para>When to use: By <see cref="Evaluate"/>.</para>
    /// <para>Expected outcome: The candidate with its fee and upkeep.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="unit">The Neutral unit.</param>
    /// <param name="advanced">Whether its birth hex is advanced and the tech bonus is on.</param>
    private static RehireCandidate RehireOf(MatchSettings settings, MatchUnit unit, bool advanced) =>
        new(unit.Id, unit.Type, MercenaryPrices.Fee(HireKind.Rehire, MercenaryPrices.Upkeep(settings, unit.Type, advanced)), MercenaryPrices.Upkeep(settings, unit.Type, advanced));

    /// <summary>Tells whether a seat has explored a hex or has it in its home.</summary>
    /// <remarks>
    /// <para>Purpose: A raise checks this again when the turn resolves, from the stored intel and not from the sight of that moment. With fog off every hex counts as explored.</para>
    /// <para>When to use: When filling a raise.</para>
    /// <para>Expected outcome: True when the seat may raise there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="hex">The strategic hex.</param>
    public static bool ExploredOrHome(MatchState state, SeatId seat, HexCell hex)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Checking whether {0} explored {1}", seat, hex);
        MatchSeat? found = state.Seats.FirstOrDefault(candidate => candidate.Id == seat);
        return !state.Settings.FogOfWar || (found is not null && (found.Intel.Hexes.ContainsKey(hex) || found.Home.Hexes.Contains(hex)));
    }

    /// <summary>Gives the reason that closes a whole hex.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the seat, exploration and home checks in the reference's order.</para>
    /// <para>When to use: By <see cref="Evaluate"/>.</para>
    /// <para>Expected outcome: A refusal text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that hires.</param>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="view">The perspective, or null for the full state.</param>
    private static string? BlockedReason(MatchState state, SeatId seat, HexCell hex, SeatPerspective? view)
    {
        MatchSeat? own = state.Seats.FirstOrDefault(candidate => candidate.Id == seat);
        if (own is null || !own.IsActive)
        {
            return HireMessages.NotActive;
        }

        if (view is not null && !view.Explored.Contains(hex))
        {
            return HireMessages.NotExplored;
        }

        return state.Seats.Any(other => other.Id != seat && other.IsActive && other.Home.Hexes.Contains(hex)) ? HireMessages.OtherHome : null;
    }
}
