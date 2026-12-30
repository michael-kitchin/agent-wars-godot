using AgentWars.Core.Bonuses;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Mercenaries;

/// <summary>What a seat pays and owes for its mercenaries.</summary>
/// <remarks>
/// <para>Purpose: A commander's tool shows the fee of each hire order and the upkeep of the mercenaries a seat has.</para>
/// <para>When to use: Called by the mercenary tools.</para>
/// <para>Expected outcome: Static methods.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HireFees
{
    /// <summary>Tells the fee of a hire order.</summary>
    /// <remarks>
    /// <para>Purpose: A raise costs its unit's fee for each unit, and a rehire costs the fee of the unit it brings back.</para>
    /// <para>When to use: Called when a tool lists hire orders.</para>
    /// <para>Expected outcome: The fee, or zero for a rehire whose unit is gone.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The loaded map</param>
    /// <param name="state">The match state</param>
    /// <param name="order">The hire order</param>
    public static int OfOrder(GameMap map, MatchState state, HireOrder order)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(order);
        GameLog.Trace("Pricing hire order {0}", order.Number);
        bool techOn = state.Settings.Bonuses.Tech != BonusLevel.Off;
        if (order.Kind == HireKind.Raise)
        {
            return MercenaryPrices.Fee(HireKind.Raise, MercenaryPrices.Upkeep(state.Settings, order.Type, techOn && TechRules.IsAdvanced(map, order.Cell))) * order.Count;
        }

        MatchUnit? unit = state.Units.FirstOrDefault(candidate => candidate.Id == order.NeutralUnit);
        return unit is null ? 0 : MercenaryPrices.Fee(HireKind.Rehire, MercenaryPrices.Upkeep(state.Settings, unit.Type, techOn && TechRules.IsAdvanced(map, unit.Origin.StrategicCell)));
    }

    /// <summary>Adds up the upkeep of a seat's mercenaries.</summary>
    /// <remarks>
    /// <para>Purpose: The seat pays it every turn.</para>
    /// <para>When to use: Called by the mercenary tool's funds.</para>
    /// <para>Expected outcome: The upkeep and the number of mercenaries.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The loaded map</param>
    /// <param name="state">The match state</param>
    /// <param name="seat">The seat</param>
    public static (int Upkeep, int Count) Upkeep(GameMap map, MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Adding up the upkeep of {0}", seat);
        bool techOn = state.Settings.Bonuses.Tech != BonusLevel.Off;
        MatchUnit[] mercenaries = [.. state.Units.Where(unit => unit.IsMercenary && unit.Owner.Seat == seat)];
        return (mercenaries.Where(unit => MercenaryPrices.IsHireable(unit.Type)).Sum(unit => MercenaryPrices.Upkeep(state.Settings, unit.Type, techOn && TechRules.IsAdvanced(map, unit.Origin.StrategicCell))), mercenaries.Length);
    }
}
