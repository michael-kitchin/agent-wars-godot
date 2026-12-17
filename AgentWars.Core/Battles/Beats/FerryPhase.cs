using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>What a ferry phase did.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalFerryPhaseResult</c> with the state it keeps in its database.</para>
/// <para>When to use: As the result of <see cref="FerryPhase.Apply"/>.</para>
/// <para>Expected outcome: The battle with its cargo synced, the state without eliminated parents, and the sub-units that were destroyed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The match state after the phase.</param>
/// <param name="Battle">The battle after the phase.</param>
/// <param name="Removed">The air sub-units that were destroyed, each followed by the infantry aboard it.</param>
/// <param name="Destroyed">The strategic units that were deleted because no sub-unit of theirs was left.</param>
public sealed record FerryResult(MatchState State, Battle Battle, ImmutableArray<SubUnit> Removed, ImmutableArray<MatchUnit> Destroyed);

/// <summary>Moves air units between airports after the marches.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>applyTacticalFerryPhaseOnBattle</c>. An air unit jumps to an intact airport of the battle, takes the infantry aboard along, and is lost when its destination is illegal and its origin airport is gone.</para>
/// <para>When to use: In a beat, after the marches, for the leading side and then the opposing side.</para>
/// <para>Expected outcome: Moves, stays and losses as <see cref="FerryAirportRules.ApplyOutcome"/> decides.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FerryPhase
{
    /// <summary>Applies the ferry orders of one side.</summary>
    /// <remarks>
    /// <para>Purpose: The ferry phase of a beat.</para>
    /// <para>When to use: After the marches of the beat.</para>
    /// <para>Expected outcome: With no orders, the inputs come back unchanged. Otherwise the cargo is synced to its carriers.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle and the match state.</param>
    /// <param name="orders">The ferry orders.</param>
    /// <param name="side">The side whose air units are ferried.</param>
    public static FerryResult Apply(BattleContext context, IReadOnlyCollection<BeatFerry> orders, Owner side)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(orders);
        if (orders.Count == 0)
        {
            return new FerryResult(context.State, context.Battle, [], []);
        }

        GameLog.Debug("Ferrying {0} orders of {1} in battle {2}", orders.Count, side, context.Battle.Id);
        ImmutableArray<SubUnit> units = context.Battle.SubUnits;
        List<SubUnit> removed = [];
        HashSet<SubUnitId> destroy = [];
        foreach (BeatFerry order in orders)
        {
            int found = EmbarkedCargo.IndexOf(units, order.Unit);
            if (found < 0 || units[found].Owner != side || units[found].Type != UnitType.Air)
            {
                continue;
            }

            SubUnit air = units[found];
            switch (FerryAirportRules.ApplyOutcome(context.Battle, context.Cells, air.Cell, order.Destination, air.Owner))
            {
                case FerryOutcome.Move:
                    units = units.SetItem(found, air with { Cell = order.Destination });
                    break;
                case FerryOutcome.Destroy:
                    destroy.Add(air.Id);
                    removed.Add(air);
                    foreach (SubUnitId cargo in EmbarkedCargo.AboardAny(units, [air.Id]).Where(destroy.Add))
                    {
                        removed.Add(units.First(unit => unit.Id == cargo));
                    }

                    break;
            }
        }

        MatchState state = context.State;
        ImmutableArray<MatchUnit> destroyed = [];
        if (destroy.Count > 0)
        {
            ImmutableArray<SubUnit> before = units;
            units = [.. units.Where(unit => !destroy.Contains(unit.Id))];
            (state, destroyed) = ParentLoss.Sync(state, before, units);
        }

        return new FerryResult(state, context.Battle with { SubUnits = EmbarkedCargo.Sync(units) }, [.. removed], destroyed);
    }
}
