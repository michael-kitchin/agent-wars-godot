using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Air;

/// <summary>Plays the air strikes, the drops and the ranged fire of a beat.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>applyTacticalAirStrikeThenRangedPhaseOnBattle</c>. Strikes come sorted by attacker cell and unit, then drops, then ranged fire, then shots at infrastructure. One random stream serves them all, in that order.</para>
/// <para>When to use: In every beat, after the opponent's marches were checked and the opponent boarded, and when a plan is projected.</para>
/// <para>Expected outcome: The state and the battle after the phase, with the ledgers the report reads. Parents with no sub-unit left are deleted.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AirRangedPhase
{
    /// <summary>Runs the phase.</summary>
    /// <remarks>
    /// <para>Purpose: The whole of the reference's air and ranged phase over the state of the port.</para>
    /// <para>When to use: At the start of the fighting of a beat.</para>
    /// <para>Expected outcome: See <see cref="AirRangedResult"/>. The draws come from <paramref name="source"/> in the reference's order.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="start">The battle and the match state before the phase.</param>
    /// <param name="orders">The orders of the phase.</param>
    /// <param name="only">The side whose orders run, or null to run the orders of both sides.</param>
    /// <param name="source">The combat stream of the beat.</param>
    public static AirRangedResult Run(BattleContext start, AirRangedOrders orders, Owner? only, IRandomSource source)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(orders);
        ArgumentNullException.ThrowIfNull(source);
        GameLog.Debug("Playing the air and ranged phase of battle {0}, {1} strikes, {2} shots", start.Battle.Id, orders.Strikes.Length, orders.Ranged.Length);
        var run = new AirRangedRun(start, only, source);
        run.Strikes(orders);
        run.Drops(orders);
        run.Ranged(orders);
        return run.Finish();
    }

    /// <summary>Sorts strikes by attacker cell and then by unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>sortTacticalAirStrikesForStrategicPhaseOrder</c>. A strike of an unknown unit sorts first.</para>
    /// <para>When to use: Before the strikes are played, and by tests.</para>
    /// <para>Expected outcome: A new list. The sort is stable.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="strikes">The strikes.</param>
    /// <param name="units">The sub-units on the field.</param>
    public static ImmutableArray<BeatStrike> Sorted(IEnumerable<BeatStrike> strikes, IReadOnlyList<SubUnit> units)
    {
        ArgumentNullException.ThrowIfNull(strikes);
        ArgumentNullException.ThrowIfNull(units);
        string CellText(BeatStrike strike) => units.FirstOrDefault(unit => unit.Id == strike.Unit)?.Cell.ToString() ?? string.Empty;
        return [.. strikes
            .OrderBy(CellText, ReferenceOrder.Comparer)
            .ThenBy(strike => strike.Unit.ToString(), ReferenceOrder.Comparer)];
    }
}
