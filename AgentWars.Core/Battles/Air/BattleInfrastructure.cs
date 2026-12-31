using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Air;

/// <summary>An air strike on the infrastructure of a battle's core.</summary>
/// <remarks>
/// <para>Purpose: The infrastructure branch of the reference's <c>applyTacticalAirStrikeThenRangedPhaseOnBattle</c> with <c>applyInfrastructureDestructionEffects</c>. A strike on the core rolls its attack, destroys a cell on a hit and then meets the counter-fire of the infrastructure, with a hit number of 3 for urban, 7 for an airport and 3 for a seaport.</para>
/// <para>When to use: For each strike order that names urban, airport or seaport, after its checks.</para>
/// <para>Expected outcome: The state changes as the reference's database does. The battle's own copy is read again later with <see cref="BattleRefresh"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleInfrastructure
{
    /// <summary>Plays one strike on infrastructure.</summary>
    /// <remarks>
    /// <para>Purpose: Attack roll, destruction and counter-fire in the reference's order. A cell outside the core, or an attacker that is not an air unit, takes no roll.</para>
    /// <para>When to use: In the air phase of a beat.</para>
    /// <para>Expected outcome: The state after the hit, and an event when a cell turned to rubble or air units were lost. The striker is marked lost when the counter-fire hits, with no killer.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle, whose sub-units are the live ones.</param>
    /// <param name="state">The match state now.</param>
    /// <param name="attacker">The striking air sub-unit.</param>
    /// <param name="target">The struck cell and the kind of infrastructure.</param>
    /// <param name="roll">The dice, the casualties and the ledger of the steps lost.</param>
    public static (MatchState State, InfrastructureEvent? Event) Strike(BattleContext context, MatchState state, SubUnit attacker, (HexCell Cell, StrikeTarget Type) target, (BattleDice Dice, AirCasualties Casualties, SubUnitHits Hits) roll)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(attacker);
        GameLog.Debug("Resolving an infrastructure strike of {0} on {1}", attacker.Id, target.Cell);
        (BattleDice dice, AirCasualties casualties, SubUnitHits ledger) = roll;
        if (!StrikeChecks.StaysOnContestedHex(context, target.Cell) || attacker.Type != UnitType.Air)
        {
            return (state, null);
        }

        if (!dice.Roll(DieRollKind.AirStrike, attacker.Owner, attacker.Type, target.Cell, BattleHitNumbers.AirStrike(context, attacker, 0)))
        {
            return (state, null);
        }

        DestructionOutcome outcome = Destroy(context with { State = state }, target, dice);
        InfrastructureEvent? lost = outcome.Rubbled > 0 || !outcome.AirUnits.IsEmpty
            ? new InfrastructureEvent(context.Battle.Hex, target.Type, outcome.Rubbled, outcome.AirUnits.Length)
            : null;
        foreach (MatchUnit parent in outcome.AirUnits)
        {
            foreach (SubUnit unit in context.Battle.SubUnits.Where(candidate => candidate.Parent == parent.Id))
            {
                casualties.MarkBasedLoss(unit.Id, attacker.Id);
            }
        }

        // The roll is always made. A striker that the strike already marked takes no damage.
        if (dice.Roll(DieRollKind.CounterFire, null, null, target.Cell, CombatValues.CounterFireThreshold(target.Type), target.Type)
            && !casualties.Marked(attacker.Id) && ledger.Hit(attacker, attacker.Cell))
        {
            casualties.MarkByAirStrike(context.Battle.SubUnits, attacker.Id, []);
        }

        return (outcome.State, lost);
    }

    /// <summary>Destroys infrastructure of the battle's hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>applyInfrastructureDestructionEffects</c> as a battle calls it. An urban strike takes exactly the struck cell, which must still be urban. An airport or seaport strike takes a random cell of that kind in the whole hex, and a fortified cell loses its fortification instead of turning to rubble.</para>
    /// <para>When to use: After a strike hit.</para>
    /// <para>Expected outcome: Rubble, stripped fortifications, destroyed air units and a pruned build queue in the state. An airport strike that rubbles a cell also destroys the air units based at the hex. An airport or seaport strike takes one draw when the hex still has one.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle with the state to change.</param>
    /// <param name="target">The struck cell and the kind of infrastructure.</param>
    /// <param name="dice">The beat's dice, for the random pick.</param>
    public static DestructionOutcome Destroy(BattleContext context, (HexCell Cell, StrikeTarget Type) target, BattleDice dice)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(dice);
        MatchState state = context.State;
        HexCell hex = context.Battle.Hex;
        HexInfrastructure current = CellFeatures.Count(context.Map, state, hex);
        if (target.Type == StrikeTarget.Urban)
        {
            return TargetedUrban(context, target.Cell);
        }

        int available = target.Type == StrikeTarget.Airport ? current.Airports : current.Seaports;
        if (available <= 0 || target.Type == StrikeTarget.Units)
        {
            return new DestructionOutcome(state, 0, 0, []);
        }

        List<HexCell> pool = [.. CellFeatures.Of(context.Map, hex).Order().Where(cell => Eligible(context, state, cell, target.Type))];
        if (pool.Count == 0)
        {
            return new DestructionOutcome(state, 0, 0, []);
        }

        HexCell picked = pool[(int)Math.Floor(dice.Next() * pool.Count)];
        if (Strip(state, hex, picked) is { } stripped)
        {
            return new DestructionOutcome(stripped, 0, 1, []);
        }

        state = InfrastructureDamage.Destroy(context.Map, state, picked, target.Type == StrikeTarget.Airport ? new TacticalFeatures(false, true, false) : new TacticalFeatures(false, false, true));
        ImmutableArray<MatchUnit> airUnits = [];
        if (target.Type == StrikeTarget.Airport)
        {
            (state, airUnits) = BasedAirLoss.Remove(state, hex);
        }

        return new DestructionOutcome(QueuePruning.Apply(context.Map, state, hex), 1, 0, airUnits);
    }

    /// <summary>Rubbles the struck urban cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's targeted urban branch: the cell must be core, still urban and not rubble, and a fortified cell loses its fortification instead.</para>
    /// <para>When to use: By <see cref="Destroy"/>.</para>
    /// <para>Expected outcome: The outcome, with nothing changed when the cell does not qualify.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static DestructionOutcome TargetedUrban(BattleContext context, HexCell cell)
    {
        MatchState state = context.State;
        HexCell hex = context.Battle.Hex;
        if (!context.Area.IsCore(cell) || state.Rubble.ContainsKey(cell) || !CellFeatures.Now(context.Map, state, cell).IsUrban)
        {
            return new DestructionOutcome(state, 0, 0, []);
        }

        if (Strip(state, hex, cell) is { } stripped)
        {
            return new DestructionOutcome(stripped, 0, 1, []);
        }

        MatchState rubbled = InfrastructureDamage.Destroy(context.Map, state, cell, new TacticalFeatures(true, false, false));
        return new DestructionOutcome(QueuePruning.Apply(context.Map, rubbled, hex), 1, 0, []);
    }

    /// <summary>Tells whether a cell can be picked for an airport or seaport hit.</summary>
    /// <remarks>
    /// <para>Purpose: The pool of the random pick: a cell with the feature that is not rubble.</para>
    /// <para>When to use: By <see cref="Destroy"/>.</para>
    /// <para>Expected outcome: True for a cell that still holds the feature.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static bool Eligible(BattleContext context, MatchState state, HexCell cell, StrikeTarget type)
    {
        TacticalFeatures features = CellFeatures.Now(context.Map, state, cell);
        return !state.Rubble.ContainsKey(cell) && (type == StrikeTarget.Airport ? features.IsAirport : features.IsSeaport);
    }

    /// <summary>Strips one fortification from a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the state without it, or none when the cell is not fortified.</para>
    /// <para>When to use: By the destruction methods.</para>
    /// <para>Expected outcome: The new state, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState? Strip(MatchState state, HexCell hex, HexCell cell) =>
        state.FortifiedCells.TryGetValue(hex, out ImmutableSortedSet<HexCell>? fortified) && fortified.Contains(cell)
            ? state with { FortifiedCells = state.FortifiedCells.SetItem(hex, fortified.Remove(cell)) }
            : null;
}
