using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles;

/// <summary>Works out again who fights an open battle after a seat changed its kind.</summary>
/// <remarks>
/// <para>Purpose: A seat that a person played can be handed to an AI commander, and back, while a tactical battle is open. The battle goes on with the parties its new kinds give, by the rules that already exist for that shape.</para>
/// <para>When to use: After <see cref="SeatHandover"/> changed a seat. It also does nothing harmful when no seat changed.</para>
/// <para>Expected outcome: The same state object when no battle is open or the parties stay as they were. Otherwise the battle has the new lead, opposing party and shape, a quiet-beat streak of 0 for two parties and none for a battle with a person, no remembered beat activity, and a callback stash that follows the kinds. No battle ends, no number is drawn, and the beat number, sub-units, transports and destroyed list stay.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleHandover
{
    /// <summary>Applies the change of kinds to the open battle.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the open battle consistent with the seats' kinds.</para>
    /// <para>When to use: At the end of each handover.</para>
    /// <para>Expected outcome: As the class describes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state after the seat changed.</param>
    public static MatchState Apply(MatchState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Battle is not { } battle)
        {
            return state;
        }

        BattleParties parties = Reparty(state, battle.Parties);
        if (parties == battle.Parties)
        {
            return state;
        }

        GameLog.Debug("Battle {0} changes shape from {1} to {2} after a handover", battle.Id, battle.Parties.Shape, parties.Shape);
        MatchState next = state with
        {
            Battle = battle with
            {
                Parties = parties,
                QuietBeatStreak = parties.Shape == BattleShape.TwoParty ? 0 : null,
                LastBeatActivity = null,
            },
        };
        return Restash(next, parties);
    }

    /// <summary>Works out the parties again from the seats' kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Uses <see cref="BattleParties.For"/> for every pair that it handles, and the seat as lead for an AI side against Neutral, which <see cref="BattleParties.For"/> leaves out because no such battle may start.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The parties, or the old ones when no rule gives others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="old">The parties as they were.</param>
    private static BattleParties Reparty(MatchState state, BattleParties old)
    {
        BattleParties? found = BattleParties.For(state, [old.Lead, old.Opposing]);
        if (found is not null)
        {
            return found;
        }

        Owner seat = old.Lead.Seat is null ? old.Opposing : old.Lead;
        Owner other = old.Lead.Seat is null ? old.Lead : old.Opposing;
        return other.Seat is null && seat.Seat is not null ? new BattleParties(seat, other, BattleShape.TwoParty) : old;
    }

    /// <summary>Makes the callback stash follow the kinds of the parties.</summary>
    /// <remarks>
    /// <para>Purpose: An AI side in a battle keeps its callbacks in the stash and has none in its memory, so that no callback fires inside the battle. A side that went back to a person has no entry.</para>
    /// <para>When to use: By <see cref="Apply"/>, after the parties changed.</para>
    /// <para>Expected outcome: A new AI party gets an entry with its present callbacks, which are then cleared. An entry of a seat that is no longer an AI seat is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state with the new parties.</param>
    /// <param name="parties">The new parties.</param>
    private static MatchState Restash(MatchState state, BattleParties parties)
    {
        List<SeatCallbacks> entries = [.. (state.CallbackStash ?? CallbackStash.None).Seats.Where(entry => IsAi(state, entry.Seat))];
        MatchState next = state;
        foreach (Owner owner in new[] { parties.Lead, parties.Opposing })
        {
            if (owner.Seat is { } seat && IsAi(state, seat) && entries.All(entry => entry.Seat != seat))
            {
                MatchSeat row = state.Seats.First(candidate => candidate.Id == seat);
                entries.Add(new SeatCallbacks(seat, row.Memory.Callbacks));
                next = next.WithSeat(seat, own => own with { Memory = own.Memory with { Callbacks = [] } });
            }
        }

        return next with { CallbackStash = new CallbackStash([.. entries]) };
    }

    /// <summary>Says whether a seat is an AI seat in a state.</summary>
    /// <remarks>
    /// <para>Purpose: A handover changes the parties only when their kinds changed.</para>
    /// <para>When to use: By the handover.</para>
    /// <para>Expected outcome: False for a seat that the state does not hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static bool IsAi(MatchState state, SeatId seat) => state.Seats.Any(candidate => candidate.Id == seat && candidate.Kind == SeatKind.Ai);
}
