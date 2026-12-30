using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>What a loss or damage record says about a hit.</summary>
/// <remarks>
/// <para>Purpose: Carries the facts that a hit's caller knows, so that applying a hit stays a short call.</para>
/// <para>When to use: Built by the combat step that deals the hit.</para>
/// <para>Expected outcome: The values the records of the hit carry.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex to record.</param>
/// <param name="Cause">What deals the hit.</param>
/// <param name="By">The owner that deals it, or null.</param>
/// <param name="Killers">The units that dealt it, recorded when the hit destroys.</param>
internal sealed record HitSource(HexCell Cell, LossCause Cause, Owner? By, ImmutableArray<UnitId> Killers = default);

/// <summary>Applies combat hits to units. It is the only code that does.</summary>
/// <remarks>
/// <para>Purpose: One rule for who takes a hit and what the hit does.</para>
/// <para>When to use: By every combat step that hits a unit.</para>
/// <para>Expected outcome: With step losses off every hit destroys the first unit in casualty order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class CombatHits
{
    /// <summary>Picks the unit that takes the next hit.</summary>
    /// <remarks>
    /// <para>Purpose: The casualty order picks the type, and among units of that type the one with the most hits left takes the hit.</para>
    /// <para>When to use: Before <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The candidate, with ties keeping the order given, or null when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="candidates">The units that this fight has not destroyed.</param>
    public static MatchUnit? NextVictim(CombatLedger ledger, IReadOnlyList<MatchUnit> candidates)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(candidates);
        MatchUnit? best = null;
        int bestHits = 0;
        bool stepLosses = ledger.State.Settings.StepLosses;
        foreach (MatchUnit candidate in candidates)
        {
            // With step losses off every unit has one hit left, so the state need not be searched.
            int left = stepLosses ? UnitStrength.HitsLeft(ledger.State.Settings, Current(ledger, candidate)) : 1;
            int order = best is null ? -1 : CombatValues.CompareCasualtyOrder(candidate.Type, best.Type);
            if (order < 0 || (order == 0 && left > bestHits))
            {
                best = candidate;
                bestHits = left;
            }
        }

        return best;
    }

    /// <summary>Applies one hit to a unit.</summary>
    /// <remarks>
    /// <para>Purpose: A unit with more than one hit left loses a step, and any other is destroyed.</para>
    /// <para>When to use: After a fortification did not take the hit.</para>
    /// <para>Expected outcome: True when the unit was destroyed. A damaged unit keeps its place in the unit list and keeps its cargo.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="victim">The unit hit, which may be an older record of it.</param>
    /// <param name="source">What the records say about the hit.</param>
    public static bool Apply(CombatLedger ledger, MatchUnit victim, HitSource source)
    {
        ArgumentNullException.ThrowIfNull(ledger);
        ArgumentNullException.ThrowIfNull(victim);
        ArgumentNullException.ThrowIfNull(source);
        MatchUnit current = Current(ledger, victim);
        if (UnitStrength.HitsLeft(ledger.State.Settings, current) > 1)
        {
            MatchUnit damaged = current with { StepsLost = current.StepsLost + 1 };
            ledger.State = ledger.State with { Units = [.. ledger.State.Units.Select(unit => unit.Id == damaged.Id ? damaged : unit)] };
            ledger.Damage.Add(new UnitDamage(damaged.Id, damaged.Owner, source.Cell, source.Cause, source.By));
            return false;
        }

        CombatLosses.RemoveKeepingCargo(ledger, current, source.Cell, source.Cause, source.By, source.Killers);
        return true;
    }

    /// <summary>Reads a unit as the ledger has it now.</summary>
    /// <remarks>
    /// <para>Purpose: The lists of a fight hold records taken before it, which a hit can make out of date.</para>
    /// <para>When to use: Before reading a unit's steps.</para>
    /// <para>Expected outcome: The record with the same ID in the state, or the one given when the state does not hold it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="unit">The unit.</param>
    private static MatchUnit Current(CombatLedger ledger, MatchUnit unit) => ledger.State.Units.FirstOrDefault(candidate => candidate.Id == unit.Id) ?? unit;
}
