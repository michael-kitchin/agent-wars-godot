using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Losses;
using AgentWars.Core.Memories;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles;

/// <summary>Writes the units a battle destroys into every commander's loss notes.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>battleParentLossNotes</c>: a parent destroyed whole in a battle never reaches the turn's loss capture, so the notes of the commanders would miss it.</para>
/// <para>When to use: Each time a battle deletes strategic parents.</para>
/// <para>Expected outcome: Each active AI seat holds a battle note listing the units, its own in one column and the others' in the other. The turn's own row is not touched.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleLossNotes
{
    /// <summary>Names the side that destroyed a unit of the given owner in this battle.</summary>
    /// <remarks>
    /// <para>Purpose: A battle has exactly two parties, so the responsible side is the other party.</para>
    /// <para>When to use: Once for each destroyed parent.</para>
    /// <para>Expected outcome: The other party as a one-item list, or null when the owner is not a party.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null battle.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="victim">The owner of the destroyed unit.</param>
    public static ImmutableArray<Owner>? ResponsibleOwners(Battle battle, Owner victim)
    {
        ArgumentNullException.ThrowIfNull(battle);
        if (victim == battle.Parties.Opposing)
        {
            return [battle.Parties.Lead];
        }

        return victim == battle.Parties.Lead ? [battle.Parties.Opposing] : null;
    }

    /// <summary>Turns a destroyed parent into a loss row.</summary>
    /// <remarks>
    /// <para>Purpose: Loss notes hold units with an id and an attribution, and a battle loss has no killer units.</para>
    /// <para>When to use: Once for each destroyed parent.</para>
    /// <para>Expected outcome: The unit with its id, owner, hex and the party responsible.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="parent">The destroyed parent.</param>
    /// <param name="battle">The battle.</param>
    public static LostUnit LostUnitOf(DestroyedBattleParent parent, Battle battle)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(battle);
        return new LostUnit(parent.Unit.Type, parent.DisplayName, parent.Id, new LossAttribution(parent.Owner, parent.Hex, ResponsibleOwners(battle, parent.Owner), []));
    }

    /// <summary>Writes the new units into every active AI seat's battle note.</summary>
    /// <remarks>
    /// <para>Purpose: A seat's own parents go in its own column and every other owner's in the other column, as for a normal turn.</para>
    /// <para>When to use: By the list of destroyed parents of a battle, with only the units that are new.</para>
    /// <para>Expected outcome: The note of each active AI seat for this battle and turn holds its old units plus the new ones, each unit once. An empty list changes nothing.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="parents">The new parents.</param>
    public static MatchState Write(MatchState state, Battle battle, IReadOnlyList<DestroyedBattleParent> parents)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(parents);
        if (parents.Count == 0)
        {
            return state;
        }

        GameLog.Debug("Writing {0} destroyed parents into the loss notes of battle {1}", parents.Count, battle.Id);
        LostUnit[] units = [.. parents.Select(parent => LostUnitOf(parent, battle))];
        MatchState current = state;
        foreach (MatchSeat seat in state.Seats.Where(seat => seat.Kind == Seats.SeatKind.Ai && seat.IsActive))
        {
            current = current.WithSeat(seat.Id, own => own with { Memory = own.Memory with { BattleLosses = Merge(own.Memory.BattleLosses, Owner.Of(seat.Id), battle, units) } });
        }

        return current;
    }

    /// <summary>Merges the units into the seat's note for the battle.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>mergeBattleLossesForSeat</c>.</para>
    /// <para>When to use: Once for each active AI seat.</para>
    /// <para>Expected outcome: The notes with this battle's note added or extended. A unit already in either column is not added again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="notes">The seat's battle notes.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="battle">The battle.</param>
    /// <param name="units">The units to add.</param>
    private static ImmutableArray<BattleLossEntry> Merge(ImmutableArray<BattleLossEntry> notes, Owner seat, Battle battle, LostUnit[] units)
    {
        BattleLossEntry? stored = notes.FirstOrDefault(note => note.Battle == battle.Id && note.TurnNumber == battle.StrategicTurn);
        PlayerLossSummary own = LossSummaryJson.Read(stored?.OwnLossJson);
        PlayerLossSummary others = LossSummaryJson.Read(stored?.OtherLossJson);
        HashSet<UnitId> seen = [.. own.UnitIds(), .. others.UnitIds()];
        foreach (LostUnit unit in units)
        {
            if (unit.Unit is { } id && !seen.Add(id))
            {
                continue;
            }

            if (unit.Attribution?.Owner == seat)
            {
                own = own with { Other = [.. own.Other, unit] };
            }
            else
            {
                others = others with { Other = [.. others.Other, unit] };
            }
        }

        var written = new BattleLossEntry(battle.Id, battle.StrategicTurn, LossSummaryJson.Write(own), LossSummaryJson.Write(others));
        return stored is null ? [.. notes, written] : [.. notes.Select(note => note == stored ? written : note)];
    }
}
