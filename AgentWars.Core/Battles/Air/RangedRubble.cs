using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Air;

/// <summary>Rubble that ranged fire makes in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>tacticalRangedInfrastructureRubble.ts</c> and <c>recordTacticalRangedRubble</c>. A shot that kills a unit on a cell, or hits infrastructure alone, turns the cell to rubble when it holds strikeable infrastructure. A fortified cell loses its fortification and stays as it is.</para>
/// <para>When to use: After ranged combat, once for each cell that had a direct-fire kill, and for each infrastructure-only shot that hit.</para>
/// <para>Expected outcome: The state has the rubble, a pruned build queue and, for an airport, no air units based at the hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RangedRubble
{
    /// <summary>Rubbles one cell of the battle's hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>applyTacticalRangedRubbleToCell</c>. A cell outside the hex is left alone. A fortified cell loses its fortification and does not count as changed. A cell with a feature, or a row with none, turns to rubble with every feature gone. A cell with no row at all gets a rubble row only when it lies on a transport corridor.</para>
    /// <para>When to use: See the type.</para>
    /// <para>Expected outcome: One rubbled cell, one stripped fortification or nothing. The air units at the hex go with a rubbled airport.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle, for its map and hex.</param>
    /// <param name="state">The match state to change.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="insertCorridor">Whether a cell with no row may get a rubble row.</param>
    public static DestructionOutcome Apply(BattleContext context, MatchState state, HexCell cell, bool insertCorridor)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Rubbling the cell {0} of a battle, insert {1}", cell, insertCorridor);
        GameMap map = context.Map;
        HexCell hex = context.Battle.Hex;
        if (map.Profile.Resolutions.StrategicParentCell(cell) != hex)
        {
            return new DestructionOutcome(state, 0, 0, []);
        }

        if (state.FortifiedCells.TryGetValue(hex, out ImmutableSortedSet<HexCell>? fortified) && fortified.Contains(cell))
        {
            return new DestructionOutcome(state with { FortifiedCells = state.FortifiedCells.SetItem(hex, fortified.Remove(cell)) }, 0, 1, []);
        }

        if (state.Rubble.ContainsKey(cell))
        {
            return new DestructionOutcome(state, 0, 0, []);
        }

        if (!HasRow(map, cell))
        {
            return insertCorridor ? Rubble(context, state, cell, false) : new DestructionOutcome(state, 0, 0, []);
        }

        return Rubble(context, state, cell, CellFeatures.Now(map, state, cell).IsAirport);
    }

    /// <summary>Rubbles a cell and records the event, when the cell changed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>recordTacticalRangedRubble</c>. It is checked against the battle and the rows as the phase read them, and the change is written to the live state.</para>
    /// <para>When to use: See the type. The caller skips cells it has already rubbled in the phase.</para>
    /// <para>Expected outcome: The event names the enclosing hex and the kind of the cell before the rubble: airport, then seaport, then urban. No event when nothing changed.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="read">The battle and the rows as the phase read them.</param>
    /// <param name="live">The match state now.</param>
    /// <param name="cell">The cell.</param>
    public static (MatchState State, InfrastructureEvent? Event) Record(BattleContext read, MatchState live, HexCell cell)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(live);
        if (!Fire.StrikeableInfrastructure.Holds(read, cell) || !StrikeChecks.StaysOnContestedHex(read, cell))
        {
            return (live, null);
        }

        TacticalFeatures before = CellFeatures.Now(read.Map, read.State, cell);
        StrikeTarget type = before.IsAirport ? StrikeTarget.Airport : before.IsSeaport ? StrikeTarget.Seaport : StrikeTarget.Urban;
        bool corridor = Fire.StrikeableInfrastructure.HasCorridor(read.Map, cell, read.Battle.Rubble);
        DestructionOutcome outcome = Apply(read with { State = live }, live, cell, corridor);
        return outcome.Rubbled > 0
            ? (outcome.State, new InfrastructureEvent(read.Battle.Hex, type, outcome.Rubbled, outcome.AirUnits.Length))
            : (outcome.State, null);
    }

    /// <summary>Turns a cell to rubble.</summary>
    /// <remarks>
    /// <para>Purpose: Every feature of the cell is destroyed, the build queue is pruned, and an airport takes the air units of the hex with it.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The outcome with one rubbled cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static DestructionOutcome Rubble(BattleContext context, MatchState state, HexCell cell, bool hadAirport)
    {
        MatchState rubbled = InfrastructureDamage.Destroy(context.Map, state, cell, new TacticalFeatures(true, true, true));
        ImmutableArray<MatchUnit> airUnits = [];
        if (hadAirport)
        {
            (rubbled, airUnits) = BasedAirLoss.Remove(rubbled, context.Battle.Hex);
        }

        return new DestructionOutcome(QueuePruning.Apply(context.Map, rubbled, context.Battle.Hex), 1, 0, airUnits);
    }

    /// <summary>Tells whether a cell has a row of its own in the reference's table.</summary>
    /// <remarks>
    /// <para>Purpose: A cell has a row when it holds a feature or has a kind other than its hex.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: True for such a cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static bool HasRow(GameMap map, HexCell cell)
    {
        if (!map.TacticalCells.TryGetValue(cell, out TacticalCell found))
        {
            return false;
        }

        HexCell parent = map.Profile.Resolutions.StrategicParentCell(cell);
        return found.IsUrban || found.IsAirport || found.IsSeaport || (map.Hexes.TryGetValue(parent, out StrategicHex? hex) && found.Terrain != hex.Terrain);
    }
}
