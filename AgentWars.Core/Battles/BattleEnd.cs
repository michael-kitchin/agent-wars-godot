using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Logging;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles;

/// <summary>What closing a battle leaves behind.</summary>
/// <remarks>
/// <para>Purpose: The state after the battle and the units it destroyed, for the strategic update.</para>
/// <para>When to use: As the result of <see cref="BattleSession.End"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The match with no battle.</param>
/// <param name="Destroyed">The parents the battle removed, in the order they were recorded.</param>
public sealed record BattleEnd(MatchState State, ImmutableArray<DestroyedBattleParent> Destroyed)
{
    /// <summary>Closes the battle of a match.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>endTacticalBattleSessionCore</c>: restores the transport links, optionally removes parents that fell below half, or with step losses sets each parent's steps from its survivors, restores the commanders' subscriptions and clears the battle.</para>
    /// <para>When to use: By <see cref="BattleSession.End"/>.</para>
    /// <para>Expected outcome: The state with no battle, baseline or stash, and the destroyed parents.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null state.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="mode">How the battle is closed.</param>
    internal static BattleEnd Close(MatchState state, BattleEndMode mode)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Battle is not { } battle)
        {
            return new BattleEnd(Cleared(state), []);
        }

        GameLog.Debug("Ending battle {0} in mode {1}", battle.Id, mode);
        HashSet<UnitId> parents = [.. battle.SubUnits.Select(unit => unit.Id.Parent)];
        MatchState current = RestoreTransports(state, parents);
        if (current.Settings.StepLosses)
        {
            current = WriteBackSteps(current, battle);
        }
        else if (mode != BattleEndMode.Plain)
        {
            bool remain = mode == BattleEndMode.TwoParty ? BothParties(battle) : HumanAndOpponent(current, battle);
            if (remain)
            {
                (current, battle) = EliminateWeakened(current, battle);
            }
        }

        MatchState restored = ServiceBattleCredit.Apply(state, RestoreCallbacks(current), battle);
        return new BattleEnd(Cleared(restored), battle.DestroyedParents);
    }

    /// <summary>Tells whether both parties of a two-party battle still hold a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The two-party exit removes parents only while both parties remain.</para>
    /// <para>When to use: By <see cref="Close"/>.</para>
    /// <para>Expected outcome: True when the lead and the opposing party each own a sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    private static bool BothParties(Battle battle) =>
        battle.Parties.Shape == BattleShape.TwoParty && battle.SubUnits.Any(unit => unit.Owner == battle.Parties.Lead) && battle.SubUnits.Any(unit => unit.Owner == battle.Parties.Opposing);

    /// <summary>Sets each surviving parent's steps from the sub-units it has left.</summary>
    /// <remarks>
    /// <para>Purpose: With step losses a battle wears a unit down instead of removing a weakened one.</para>
    /// <para>When to use: By <see cref="Close"/>, in every mode. A parent with no sub-unit left was already removed during the beats.</para>
    /// <para>Expected outcome: A parent whose sub-units took no damage keeps its steps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle.</param>
    private static MatchState WriteBackSteps(MatchState state, Battle battle)
    {
        Dictionary<UnitId, ImmutableArray<SubUnit>> survivors = battle.SubUnits.GroupBy(unit => unit.Id.Parent).ToDictionary(group => group.Key, group => group.ToImmutableArray());
        return state with { Units = [.. state.Units.Select(unit => Worn(state.Settings, battle, unit, survivors))] };
    }

    /// <summary>One unit after its battle.</summary>
    /// <remarks>
    /// <para>Purpose: Adds up the hits left of the living sub-units and the entered hits of each sub-unit that found no room, and reads the unit's hits left from the table. A battle that holds no placed count counts every sub-unit as placed.</para>
    /// <para>When to use: By <see cref="WriteBackSteps"/>.</para>
    /// <para>Expected outcome: The unit unchanged when it has no sub-unit in the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options of the match.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="survivors">The living sub-units of each parent.</param>
    private static MatchUnit Worn(MatchSettings settings, Battle battle, MatchUnit unit, Dictionary<UnitId, ImmutableArray<SubUnit>> survivors)
    {
        if (!survivors.TryGetValue(unit.Id, out ImmutableArray<SubUnit> living))
        {
            return unit;
        }

        int entered = UnitStrength.HitsLeft(settings, unit);
        int full = BattleRanges.SubUnitCount(unit.Type);
        int placed = battle.InitialPlaced.TryGetValue(unit.Id, out int counted) && counted > 0 ? counted : full;
        int total = living.Sum(sub => UnitStrength.HitsLeft(settings, unit.Type, sub.StepsLost)) + (entered * Math.Max(0, full - placed));
        int after = BattleStrength.HitsLeftAfter(unit.Type, entered, total);
        return unit with { StepsLost = UnitStrength.MaxHits(settings, unit.Type) - after };
    }

    /// <summary>Tells whether the human and an opponent both still hold a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: A voluntary exit of the human removes parents only when neither side has been wiped out.</para>
    /// <para>When to use: By <see cref="Close"/>.</para>
    /// <para>Expected outcome: True when the lead (the human) and another owner each own a sub-unit. Always false for a battle that has no human party.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle.</param>
    private static bool HumanAndOpponent(MatchState state, Battle battle) =>
        state.CountsAsHuman(battle.Parties.Lead) && battle.SubUnits.Any(unit => unit.Owner == battle.Parties.Lead) && battle.SubUnits.Any(unit => unit.Owner != battle.Parties.Lead);

    /// <summary>Removes the parents with fewer than half their sub-units left.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>applyHumanVoluntaryBailoutStrategicParentElimination</c>: a parent is removed when <c>survivors * 2 &lt; baseline</c>, where the baseline is the count placed at the start, or the count of the type when the battle has none.</para>
    /// <para>When to use: By <see cref="Close"/>.</para>
    /// <para>Expected outcome: The parents are deleted in the order they first appear among the sub-units, each recorded in the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle.</param>
    private static (MatchState State, Battle Battle) EliminateWeakened(MatchState state, Battle battle)
    {
        MatchState current = state;
        Battle noted = battle;
        foreach (IGrouping<UnitId, SubUnit> group in battle.SubUnits.GroupBy(unit => unit.Id.Parent))
        {
            int baseline = battle.InitialPlaced.TryGetValue(group.Key, out int placed) && placed > 0 ? placed : BattleRanges.SubUnitCount(group.First().Type);
            if (baseline <= 0 || group.Count() * 2 >= baseline)
            {
                continue;
            }

            (MatchState after, ImmutableArray<MatchUnit> removed) = ParentLoss.Delete(current, group.Key);
            (current, noted) = BattleDestroyed.Record(after, noted, BattleDestroyed.Describe(removed, current.Units));
        }

        return (current, noted);
    }

    /// <summary>Puts the transport links back as they were when the battle began.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>restoreTacticalTransportBaselineForParentUnitIds</c>: boarding and ferrying in the battle change who is aboard, and the strategic map must see the baseline again.</para>
    /// <para>When to use: By <see cref="Close"/>, before parents are removed.</para>
    /// <para>Expected outcome: Every unit that is one of the parents, or aboard one, is unloaded, and then each baseline link is set again for the units that still exist.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="parents">The parents of the battle's sub-units.</param>
    private static MatchState RestoreTransports(MatchState state, HashSet<UnitId> parents)
    {
        if (state.TransportBaseline is not { } baseline || parents.Count == 0)
        {
            return state;
        }

        Dictionary<UnitId, UnitId> links = baseline.GroupBy(link => link.Land).ToDictionary(group => group.Key, group => group.Last().Naval);
        return state with { Units = [.. state.Units.Select(unit => Relinked(unit, parents, links))] };
    }

    /// <summary>Puts one unit's transport link back.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that is a parent of the battle, or aboard one, loses its link, and then a baseline link is set again.</para>
    /// <para>When to use: By <see cref="RestoreTransports"/>.</para>
    /// <para>Expected outcome: The unit with the link it had at the start of the battle, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="parents">The parents of the battle's sub-units.</param>
    /// <param name="links">The baseline carrier of each land unit.</param>
    private static MatchUnit Relinked(MatchUnit unit, HashSet<UnitId> parents, Dictionary<UnitId, UnitId> links)
    {
        bool touched = parents.Contains(unit.Id) || (unit.Carrier is { } carrier && parents.Contains(carrier));
        MatchUnit cleared = touched ? unit with { Carrier = null } : unit;
        return links.TryGetValue(unit.Id, out UnitId naval) ? cleared with { Carrier = naval } : cleared;
    }

    /// <summary>Gives the commanders back the subscriptions that the battle held.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>restoreOpponentCallbackSubscriptionsAfterTacticalBattle</c>.</para>
    /// <para>When to use: By <see cref="Close"/>.</para>
    /// <para>Expected outcome: Each stashed seat has its subscriptions again. Nothing changes without a stash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    private static MatchState RestoreCallbacks(MatchState state)
    {
        MatchState current = state;
        foreach (SeatCallbacks stashed in state.CallbackStash?.Seats ?? [])
        {
            current = current.WithSeat(stashed.Seat, own => own with { Memory = own.Memory with { Callbacks = stashed.Callbacks } });
        }

        return current;
    }

    /// <summary>Clears the battle and what only it needed.</summary>
    /// <remarks>
    /// <para>Purpose: The battle, the transport baseline and the stash end with it.</para>
    /// <para>When to use: By <see cref="Close"/>.</para>
    /// <para>Expected outcome: The state with no battle, baseline or stash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    private static MatchState Cleared(MatchState state) => state with { Battle = null, TransportBaseline = null, CallbackStash = null };
}
