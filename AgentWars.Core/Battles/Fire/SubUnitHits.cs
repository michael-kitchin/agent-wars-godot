using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Strength;

namespace AgentWars.Core.Battles.Fire;

/// <summary>Takes the hits of one phase of a beat and keeps the steps that each sub-unit has lost.</summary>
/// <remarks>
/// <para>Purpose: The world map's rule of hits, applied to sub-units: the casualty order picks the type, within a type the hit goes to the sub-unit with the most hits left, and a sub-unit with more than one hit left loses a step and stays. With step losses off every sub-unit has one hit, so a hit always destroys.</para>
/// <para>When to use: One ledger for a phase that may hit a sub-unit more than once.</para>
/// <para>Expected outcome: The ledger holds the whole number of steps lost by each sub-unit that it hit, and reads any other sub-unit from its row. So a stale row and a fresh row give the same answer, and no hit counts twice.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="settings">The options of the match.</param>
public sealed class SubUnitHits(MatchSettings settings)
{
    /// <summary>Orders sub-units by who is lost first.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>compareCasualtyOrder</c>, compared by type.</para>
    /// <para>When to use: By <see cref="NextVictim"/>. The sort must be stable, so use <c>OrderBy</c>.</para>
    /// <para>Expected outcome: Negative when the left sub-unit is lost first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Comparer<SubUnit> Casualties = Comparer<SubUnit>.Create((left, right) => CombatValues.CompareCasualtyOrder(left.Type, right.Type));

    /// <summary>The whole number of steps lost by each sub-unit that this phase hit.</summary>
    /// <remarks>
    /// <para>Purpose: A sub-unit can be hit again before its row is written back.</para>
    /// <para>When to use: Read through <see cref="StepsLost"/>.</para>
    /// <para>Expected outcome: No entry for a sub-unit that was not hit, or that its first hit destroyed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<SubUnitId, int> _lost = [];

    /// <summary>The rows behind <see cref="Damage"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the order of the hits.</para>
    /// <para>When to use: Added to by <see cref="Hit"/>.</para>
    /// <para>Expected outcome: One row for each step lost.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<SubUnitDamage> _damage = [];

    /// <summary>The steps taken so far that left their sub-unit standing, in order.</summary>
    public ImmutableArray<SubUnitDamage> Damage => [.. _damage];

    /// <summary>The hits that a sub-unit can still take, the last of which destroys it.</summary>
    /// <remarks>
    /// <para>Purpose: The strength of a sub-unit at this point of the phase.</para>
    /// <para>When to use: When a victim is chosen or a hit is applied.</para>
    /// <para>Expected outcome: At least 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit.</param>
    public int HitsLeft(SubUnit unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return UnitStrength.HitsLeft(settings, unit.Type, StepsLost(unit));
    }

    /// <summary>Picks the sub-unit that takes the next hit.</summary>
    /// <remarks>
    /// <para>Purpose: Casualty order first, then the most hits left, then the given order.</para>
    /// <para>When to use: For each hit, over the sub-units that still stand.</para>
    /// <para>Expected outcome: The victim, or null when there is no candidate.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="candidates">The sub-units that may take the hit.</param>
    public SubUnit? NextVictim(IEnumerable<SubUnit> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        return candidates.OrderBy(unit => unit, Casualties).ThenByDescending(HitsLeft).FirstOrDefault();
    }

    /// <summary>Applies one hit.</summary>
    /// <remarks>
    /// <para>Purpose: Destroys a sub-unit on its last hit and takes one step from it otherwise.</para>
    /// <para>When to use: After a fortification had its chance to absorb the hit.</para>
    /// <para>Expected outcome: True when the sub-unit is destroyed, which the caller removes. False when it lost a step, which is added to <see cref="Damage"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="victim">The sub-unit that is hit.</param>
    /// <param name="cell">The cell that it stands on.</param>
    public bool Hit(SubUnit victim, HexCell cell)
    {
        if (HitsLeft(victim) <= 1)
        {
            return true;
        }

        _lost[victim.Id] = StepsLost(victim) + 1;
        _damage.Add(new SubUnitDamage(victim.Id, victim.Owner, cell));
        return false;
    }

    /// <summary>Puts the current steps into a list of sub-units.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the phase's damage into the battle.</para>
    /// <para>When to use: After the hits, also when nothing was destroyed.</para>
    /// <para>Expected outcome: The same sub-units in the same order with their current steps. The same list when nothing was damaged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The sub-units.</param>
    public ImmutableArray<SubUnit> Write(ImmutableArray<SubUnit> units) =>
        _lost.Count == 0 ? units : [.. units.Select(unit => _lost.TryGetValue(unit.Id, out int steps) && steps != unit.StepsLost ? unit with { StepsLost = steps } : unit)];

    /// <summary>The steps that a sub-unit has lost at this point of the phase.</summary>
    /// <remarks>
    /// <para>Purpose: The ledger is newer than the row that a caller holds.</para>
    /// <para>When to use: By every method that needs a sub-unit's strength.</para>
    /// <para>Expected outcome: The ledger's number, or the row's for a sub-unit that was not hit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The sub-unit.</param>
    private int StepsLost(SubUnit unit) => _lost.GetValueOrDefault(unit.Id, unit.StepsLost);
}
