using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Combat;

/// <summary>A report of the fortified cells lost in one hex.</summary>
/// <remarks>
/// <para>Purpose: One row of the fortification reports.</para>
/// <para>When to use: Built after melee and before the control step.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Owner">Its controller, or null when nobody controls it.</param>
/// <param name="Lost">How many cells were lost.</param>
/// <param name="Remaining">How many fortified cells are left.</param>
public sealed record FortificationReport(HexCell Cell, Owner? Owner, int Lost, int Remaining);

/// <summary>The fortification rules of combat.</summary>
/// <remarks>
/// <para>Purpose: A fortified hex absorbs hits for its controller's units, and attackers can strip it. Each lost cell is counted on the ledger.</para>
/// <para>When to use: By the steps that deal hits.</para>
/// <para>Expected outcome: Draws one number for each lost cell, and none when there is nothing to lose.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class FortificationCombat
{
    /// <summary>Tells whether a hex has a controller other than the attacker and at least one fortified cell.</summary>
    /// <remarks>
    /// <para>Purpose: Neutral counts as a controller.</para>
    /// <para>When to use: Before a ranged attack or a siege roll.</para>
    /// <para>Expected outcome: True for an enemy fortified hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="attacker">The attacker's owner.</param>
    public static bool IsEnemyFortified(MatchState state, HexCell cell, Owner attacker) =>
        state.Control.TryGetValue(cell, out Owner controller) && controller != attacker && FortifiedCount(state, cell) > 0;

    /// <summary>Counts the fortified cells of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the state.</para>
    /// <para>When to use: By the rules here.</para>
    /// <para>Expected outcome: Zero or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="cell">The hex.</param>
    public static int FortifiedCount(MatchState state, HexCell cell) =>
        state.FortifiedCells.TryGetValue(cell, out ImmutableSortedSet<HexCell>? cells) ? cells.Count : 0;

    /// <summary>Lets a fortification absorb a hit meant for a victim.</summary>
    /// <remarks>
    /// <para>Purpose: Only when the victim's owner controls the hex and it has a fortified cell. One number is drawn and the fortified cell at its floor times the count, in cell order, is removed. Without a fortification nothing is drawn.</para>
    /// <para>When to use: Before a hit removes a unit.</para>
    /// <para>Expected outcome: True when the hit was absorbed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="cell">The hex where the victim stands.</param>
    /// <param name="victimOwner">The victim's owner.</param>
    public static bool AbsorbHit(CombatLedger ledger, HexCell cell, Owner victimOwner) =>
        FortifiedCount(ledger.State, cell) > 0 && ledger.State.Control.TryGetValue(cell, out Owner controller) && controller == victimOwner && Strip(ledger, cell);

    /// <summary>Strips one fortified cell from a hex, whoever controls it.</summary>
    /// <remarks>
    /// <para>Purpose: A successful siege or ranged hit on a fortified hex.</para>
    /// <para>When to use: By the ranged and melee steps.</para>
    /// <para>Expected outcome: True when a cell was removed. Nothing is drawn for a hex with none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="cell">The hex.</param>
    public static bool Strip(CombatLedger ledger, HexCell cell)
    {
        if (!ledger.State.FortifiedCells.TryGetValue(cell, out ImmutableSortedSet<HexCell>? cells) || cells.Count == 0)
        {
            return false;
        }

        HexCell lost = cells[(int)Math.Floor(ledger.Dice.Next() * cells.Count)];
        ledger.State = ledger.State with { FortifiedCells = ledger.State.FortifiedCells.SetItem(cell, cells.Remove(lost)) };
        ledger.FortificationsLost[cell] = ledger.FortificationsLost.GetValueOrDefault(cell) + 1;
        return true;
    }

    /// <summary>Takes hits on victims in casualty order.</summary>
    /// <remarks>
    /// <para>Purpose: An absorbed hit is spent and stays on the same victim. Any other hit goes to <see cref="CombatHits.Apply"/>, which removes a step or destroys the unit. Hits left over when no victim is left draw nothing.</para>
    /// <para>When to use: By the steps that deal hits to the units of one hex.</para>
    /// <para>Expected outcome: The units destroyed, in order. They are already removed and recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    /// <param name="victims">The victims in casualty order.</param>
    /// <param name="hits">How many hits land.</param>
    /// <param name="source">What the records say about each hit.</param>
    public static ImmutableArray<MatchUnit> TakeHits(CombatLedger ledger, IReadOnlyList<MatchUnit> victims, int hits, HitSource source)
    {
        List<MatchUnit> left = [.. victims];
        List<MatchUnit> removed = [];
        for (int hit = 0; hit < hits && CombatHits.NextVictim(ledger, left) is { } victim; hit++)
        {
            if (AbsorbHit(ledger, victim.Cell, victim.Owner))
            {
                continue;
            }

            if (CombatHits.Apply(ledger, victim, source))
            {
                removed.Add(victim);
                left.Remove(victim);
            }
        }

        return [.. removed];
    }

    /// <summary>Builds the fortification reports.</summary>
    /// <remarks>
    /// <para>Purpose: One row for each hex that lost a cell, in cell order, with the controller and the count that is left.</para>
    /// <para>When to use: After melee and before the control step.</para>
    /// <para>Expected outcome: Rows with a count above zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The turn's ledger.</param>
    public static ImmutableArray<FortificationReport> Reports(CombatLedger ledger) =>
        [.. ledger.FortificationsLost.Where(pair => pair.Value > 0)
            .Select(pair => new FortificationReport(pair.Key, ledger.State.Control.TryGetValue(pair.Key, out Owner owner) ? owner : null, pair.Value, FortifiedCount(ledger.State, pair.Key)))];
}
