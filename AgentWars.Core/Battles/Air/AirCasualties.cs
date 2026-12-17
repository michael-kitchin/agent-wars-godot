using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Air;

/// <summary>The sub-units that an air phase marks for removal, and who caused each loss.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>toRemove</c> set and its two kill ledgers, which the air strike, the infrastructure strike and the drops share. The set keeps the order of insertion, as a JavaScript set does.</para>
/// <para>When to use: One for each air phase. The caller flushes it after each strike.</para>
/// <para>Expected outcome: A ship or an air unit that is lost takes its land cargo with it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AirCasualties
{
    /// <summary>The marked sub-units.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the order of insertion.</para>
    /// <para>When to use: By the members of this class.</para>
    /// <para>Expected outcome: Holds each id once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<SubUnitId> _toRemove = [];

    /// <summary>The losses that air strikes caused.</summary>
    /// <remarks>
    /// <para>Purpose: Backs <see cref="ByAirStrike"/>.</para>
    /// <para>When to use: By the members of this class.</para>
    /// <para>Expected outcome: One row for each lost sub-unit with a killer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<BattleKill> _byAirStrike = [];

    /// <summary>The losses that anti-air fire caused.</summary>
    /// <remarks>
    /// <para>Purpose: Backs <see cref="ByReturnFire"/>.</para>
    /// <para>When to use: By the members of this class.</para>
    /// <para>Expected outcome: One row for each shot-down striker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<BattleKill> _byReturnFire = [];

    /// <summary>The sub-units marked for removal, in the order they were marked.</summary>
    /// <remarks>
    /// <para>Purpose: What the caller removes at its next flush.</para>
    /// <para>When to use: After a strike.</para>
    /// <para>Expected outcome: No id twice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<SubUnitId> ToRemove => _toRemove;

    /// <summary>The losses that an air strike caused.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>killsByAirStrike</c>.</para>
    /// <para>When to use: For the loss lines of the beat.</para>
    /// <para>Expected outcome: One row for each lost sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<BattleKill> ByAirStrike => _byAirStrike;

    /// <summary>The air units that anti-air fire shot down.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>killsByReturnFire</c> of the air phase.</para>
    /// <para>When to use: For the loss lines of the beat.</para>
    /// <para>Expected outcome: One row for each lost sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<BattleKill> ByReturnFire => _byReturnFire;

    /// <summary>Tells whether a sub-unit is already marked.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>toRemove.has</c>.</para>
    /// <para>When to use: Before a strike or a counter-fire roll.</para>
    /// <para>Expected outcome: True for a marked sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The sub-unit.</param>
    public bool Marked(SubUnitId id) => _toRemove.Contains(id);

    /// <summary>Marks a victim and its cargo, and records the killers.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>markTacticalSubUnitCasualty</c>. A naval or air victim brings its embarked land units, and no sibling of the same parent goes with it.</para>
    /// <para>When to use: At each casualty of the air phase. Infrastructure counter-fire passes no killers, so no kill row is written.</para>
    /// <para>Expected outcome: The ids join the set once, and a kill row is added for each only when there are killers.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="units">The live sub-units.</param>
    /// <param name="victim">The lost sub-unit.</param>
    /// <param name="killers">The sub-units that caused the loss.</param>
    /// <param name="ledger">The ledger that gets the kill rows.</param>
    public void Mark(IReadOnlyList<SubUnit> units, SubUnitId victim, ImmutableArray<SubUnitId> killers, List<BattleKill> ledger)
    {
        ArgumentNullException.ThrowIfNull(units);
        ArgumentNullException.ThrowIfNull(ledger);
        List<SubUnitId> ids = [victim];
        if (units.FirstOrDefault(unit => unit.Id == victim) is { Type: UnitType.Naval or UnitType.Air })
        {
            foreach (SubUnitId cargo in EmbarkedCargo.AboardAny(units, [victim]))
            {
                if (!ids.Contains(cargo))
                {
                    ids.Add(cargo);
                }
            }
        }

        foreach (SubUnitId id in ids.Where(candidate => !_toRemove.Contains(candidate)))
        {
            _toRemove.Add(id);
            if (!killers.IsDefaultOrEmpty)
            {
                ledger.Add(new BattleKill(id, killers));
            }
        }
    }

    /// <summary>Marks a victim that an air strike caused.</summary>
    /// <remarks>
    /// <para>Purpose: Writes into <see cref="ByAirStrike"/>.</para>
    /// <para>When to use: When a strike kills a victim, or an infrastructure counter-fire kills the striker.</para>
    /// <para>Expected outcome: See <see cref="Mark"/>.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="units">The live sub-units.</param>
    /// <param name="victim">The lost sub-unit.</param>
    /// <param name="killers">The sub-units that caused the loss.</param>
    public void MarkByAirStrike(IReadOnlyList<SubUnit> units, SubUnitId victim, ImmutableArray<SubUnitId> killers) => Mark(units, victim, killers, _byAirStrike);

    /// <summary>Marks an air unit that anti-air fire shot down.</summary>
    /// <remarks>
    /// <para>Purpose: Writes into <see cref="ByReturnFire"/>.</para>
    /// <para>When to use: When counter-fire hits a striker.</para>
    /// <para>Expected outcome: See <see cref="Mark"/>.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="units">The live sub-units.</param>
    /// <param name="victim">The lost sub-unit.</param>
    /// <param name="killers">The sub-units that caused the loss.</param>
    public void MarkByReturnFire(IReadOnlyList<SubUnit> units, SubUnitId victim, ImmutableArray<SubUnitId> killers) => Mark(units, victim, killers, _byReturnFire);

    /// <summary>Forgets the marks after the caller has removed the sub-units.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>flushAirCasualties</c> clears the set, and keeps the ledgers.</para>
    /// <para>When to use: After each strike.</para>
    /// <para>Expected outcome: <see cref="ToRemove"/> is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ClearMarks() => _toRemove.Clear();

    /// <summary>Adds a kill row that is not tied to a mark.</summary>
    /// <remarks>
    /// <para>Purpose: A parent that is destroyed with its airport loses its sub-units with the strike as the cause.</para>
    /// <para>When to use: When an airport strike destroys the air units based at the hex.</para>
    /// <para>Expected outcome: The id joins the set once and gets a row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="victim">The lost sub-unit.</param>
    /// <param name="striker">The striking sub-unit.</param>
    public void MarkBasedLoss(SubUnitId victim, SubUnitId striker)
    {
        if (_toRemove.Contains(victim))
        {
            return;
        }

        _toRemove.Add(victim);
        _byAirStrike.Add(new BattleKill(victim, [striker]));
    }
}
