using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Losses;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Turns;

/// <summary>Writes what a turn left behind into the memory of each led commander.</summary>
/// <remarks>
/// <para>Purpose: Ported from the rows the reference writes at the end of a turn for each AI seat: the loss events, the loss notes of the turn and the new contacts.</para>
/// <para>When to use: Once for each resolved turn, for the led seats that are still in the match.</para>
/// <para>Expected outcome: The seats' memories with the new rows. A memory that has nothing new is returned as it was.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class TurnMemoryWrites
{
    /// <summary>Writes the rows of one turn.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Once for each turn.</para>
    /// <para>Expected outcome: The state with the memories of the active led seats changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state after the turn.</param>
    /// <param name="turn">The number of the turn that was resolved.</param>
    /// <param name="loss">The facts of the loss notes.</param>
    /// <param name="contacts">The new contacts of each led seat.</param>
    public static MatchState Write(MatchState state, int turn, TurnLossFacts loss, IReadOnlyDictionary<SeatId, ImmutableArray<UnitId>> contacts)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(loss);
        ArgumentNullException.ThrowIfNull(contacts);
        GameLog.Debug("Writing the memories of {0} led seats for turn {1}", contacts.Count, turn);
        TurnLossSummary summary = LossAttributor.Attribute(LossSummaryBuilder.Build(loss), loss);
        return state with
        {
            Seats = [.. state.Seats.Select(seat => contacts.TryGetValue(seat.Id, out ImmutableArray<UnitId> found) && seat.IsActive ? seat with { Memory = ForSeat(seat, turn, loss, summary, found) } : seat)],
        };
    }

    /// <summary>Writes the new contacts of the seats that no commander leads.</summary>
    /// <remarks>
    /// <para>Purpose: The reference keeps the list of the units a side newly saw for every side, a player's too, and a seat that is handed to a commander afterwards starts from it. The notes and loss events stay with the led seats.</para>
    /// <para>When to use: Once for each resolved turn, for the human seats that are still in the match.</para>
    /// <para>Expected outcome: The state with the contacts of those seats set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state after the turn.</param>
    /// <param name="contacts">The new contacts of each such seat.</param>
    public static MatchState WithContacts(MatchState state, IReadOnlyDictionary<SeatId, ImmutableArray<UnitId>> contacts)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(contacts);
        return state with
        {
            Seats = [.. state.Seats.Select(seat => contacts.TryGetValue(seat.Id, out ImmutableArray<UnitId> found) ? seat with { Memory = seat.Memory with { NewContacts = found } } : seat)],
        };
    }

    /// <summary>Changes the memory of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Adds its loss events, upserts its loss note and replaces its new contacts.</para>
    /// <para>When to use: By Write.</para>
    /// <para>Expected outcome: The new memory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="loss">The facts of the loss notes.</param>
    /// <param name="summary">The attributed losses.</param>
    /// <param name="contacts">The seat's new contacts.</param>
    private static CommanderMemory ForSeat(MatchSeat seat, int turn, TurnLossFacts loss, TurnLossSummary summary, ImmutableArray<UnitId> contacts)
    {
        Owner owner = Owner.Of(seat.Id);
        PlayerLossSummary own = summary.For(owner);
        PlayerLossSummary others = PlayerLossSummary.Merge(summary.ByOwner.Where(row => row.Owner != owner).Select(row => row.Summary));
        CommanderMemory memory = seat.Memory;
        return memory with
        {
            LossEvents = WithLossEvents(memory.LossEvents, turn, owner, loss),
            TurnNotes = WithNote(memory.TurnNotes, turn, LossSummaryJson.Write(own), LossSummaryJson.Write(others)),
            NewContacts = contacts,
        };
    }

    /// <summary>Adds the loss events of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's addAiLossEventsSinceConsultation: one row for each kill edge whose victim the seat lost, and none when the seat lost nothing or nothing was killed. A row for the same turn and unit replaces the old one.</para>
    /// <para>When to use: By ForSeat.</para>
    /// <para>Expected outcome: The loss events.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="events">The events so far.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="owner">The seat's owner.</param>
    /// <param name="loss">The facts of the loss notes.</param>
    private static ImmutableArray<LossEvent> WithLossEvents(ImmutableArray<LossEvent> events, int turn, Owner owner, TurnLossFacts loss)
    {
        HashSet<UnitId> removed = [.. loss.Removed.Where(unit => unit.Owner == owner).Select(unit => unit.Unit)];
        if (removed.Count == 0 || loss.Kills.IsEmpty)
        {
            return events;
        }

        List<LossEvent> result = events.IsDefault ? [] : [.. events];
        HashSet<UnitId> direct = [.. loss.DirectKills.Select(edge => edge.Victim)];
        HashSet<UnitId> returned = [.. loss.ReturnKills.Select(edge => edge.Victim)];
        foreach (KillEdge edge in loss.Kills.Where(edge => removed.Contains(edge.Victim)))
        {
            LossEventCause cause = direct.Contains(edge.Victim) ? LossEventCause.DirectFire : returned.Contains(edge.Victim) ? LossEventCause.ReturnFire : LossEventCause.MeleeOrOther;
            var row = new LossEvent(turn, edge.Victim, owner, cause, edge.Killers);
            int place = result.FindIndex(old => old.TurnNumber == turn && old.Victim == edge.Victim);
            if (place >= 0)
            {
                result[place] = row;
            }
            else
            {
                result.Add(row);
            }
        }

        return [.. result];
    }

    /// <summary>Sets the loss columns of the turn's note.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's upsertTurnLossNote: a note for the turn keeps its strategy and message, and a turn without a note gets one that has only the losses.</para>
    /// <para>When to use: By ForSeat.</para>
    /// <para>Expected outcome: The notes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="notes">The notes so far.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="own">The seat's own losses as JSON.</param>
    /// <param name="others">The other owners' losses as JSON.</param>
    private static ImmutableArray<TurnNote> WithNote(ImmutableArray<TurnNote> notes, int turn, string own, string others)
    {
        List<TurnNote> result = notes.IsDefault ? [] : [.. notes];
        int place = result.FindIndex(note => note.TurnNumber == turn);
        if (place >= 0)
        {
            result[place] = result[place] with { OwnLossJson = own, EnemyLossJson = others };
        }
        else
        {
            result.Add(new TurnNote(turn, null) { OwnLossJson = own, EnemyLossJson = others });
        }

        return [.. result];
    }
}
