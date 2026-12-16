using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;

namespace AgentWars.Core.Relations;

/// <summary>Records what changed in agreements, stances and postures, so the charts can draw them turn by turn.</summary>
/// <remarks>
/// <para>Purpose: A pure function of the history and the states before and after a step. It draws no random number and changes nothing in the game. A `SideAgreement` row is never removed, so comparing the rows finds every change of an agreement, whatever caused it: a talk, a reply, a knockout, an option change or an agreement that another one replaced. Lapsed and expired are worked out on read and never stored, so they have no version.</para>
/// <para>When to use: <see cref="Changed"/> where a talk round or a consultation settles and after a change of options. <see cref="Resolved"/> after a turn resolves.</para>
/// <para>Expected outcome: The same change recorded twice leaves the history as it was.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RelationsRecorder
{
    /// <summary>Records the agreements that changed between two states of the same turn.</summary>
    /// <remarks>
    /// <para>Purpose: Adds an entry for a new agreement, a version for a changed one and a verdict for a decision.</para>
    /// <para>When to use: After a talk round or a consultation settles, and after a change of options.</para>
    /// <para>Expected outcome: The history with the changes, or the same history when no agreement changed.</para>
    /// <para>Exceptions: An argument null exception when a state is missing.</para>
    /// </remarks>
    /// <param name="history">The history so far.</param>
    /// <param name="before">The state before the step.</param>
    /// <param name="after">The state after the step.</param>
    /// <returns>The new history.</returns>
    public static RelationsHistory Changed(RelationsHistory history, MatchState before, MatchState after)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        ImmutableArray<SideAgreement> rows = after.Diplomacy.Agreements;
        if (rows.IsDefaultOrEmpty || rows == before.Diplomacy.Agreements)
        {
            return history;
        }

        int turn = before.TurnNumber;
        RelationsHistory result = history;
        foreach (SideAgreement row in rows)
        {
            SideAgreement? prior = before.Diplomacy.Agreements.IsDefault ? null : before.Diplomacy.Agreements.FirstOrDefault(old => old.Id == row.Id);
            if (prior is null)
            {
                result = result.Put(new AgreementEntry(row.Id, row.Seat, row.Counterpart, row.Kind, row.StartTurn) { Against = row.Against });
            }

            if (prior is null || !VersionOf(row, turn).HasSameState(VersionOf(prior, turn)))
            {
                result = result.Put(VersionOf(row, turn));
            }

            if (row.Decision is { } decision && (prior is null || prior.Decision != row.Decision || prior.DecisionTurn != row.DecisionTurn || !string.Equals(prior.DecisionReason, row.DecisionReason, StringComparison.Ordinal)))
            {
                result = result.Put(new AgreementVerdict(row.Id, row.DecisionTurn ?? turn, decision, row.DecisionReason ?? string.Empty));
            }
        }

        return result;
    }

    /// <summary>Records the postures that the AI sides open a match with.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the first column of the posture strip the default posture, as the reference does, and not a "no report" outline.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: One turn-0 entry for each active AI seat, not declared, with the default posture. A human seat gets none.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="history">The history so far.</param>
    /// <param name="state">The state at the start.</param>
    /// <returns>The new history.</returns>
    public static RelationsHistory Opened(RelationsHistory history, MatchState state)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(state);
        return RelationsPostures.Read(state, 0, null).Aggregate(history, (result, posture) => result.Put(posture));
    }

    /// <summary>Records a turn that resolved.</summary>
    /// <remarks>
    /// <para>Purpose: Records the agreement changes, then the stances in force at the end of the turn, the attacks under active agreements and the posture of each AI side.</para>
    /// <para>When to use: After a turn resolves.</para>
    /// <para>Expected outcome: The history with the turn's records. The stances are those of the state before, because the turn in progress is read from the diplomacy.</para>
    /// <para>Exceptions: An argument null exception when a state is missing.</para>
    /// </remarks>
    /// <param name="history">The history so far.</param>
    /// <param name="before">The state before the turn resolved.</param>
    /// <param name="after">The state after it.</param>
    /// <param name="playback">The turn's playback, which lists the missile launches, or null.</param>
    /// <returns>The new history.</returns>
    public static RelationsHistory Resolved(RelationsHistory history, MatchState before, MatchState after, TurnPlayback? playback)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        int turn = before.TurnNumber;
        RelationsHistory result = Changed(history, before, after);
        HashSet<SeatId> ai = [.. before.Seats.Where(seat => seat.Kind == SeatKind.Ai && seat.IsActive).Select(seat => seat.Id)];
        foreach (SideStance stance in before.Diplomacy.Stances.Where(stance => ai.Contains(stance.Seat)))
        {
            result = result.Put(new StanceEntry(stance.Seat, stance.Toward, turn, stance.Stance, stance.TurnNumber) { Trust = stance.Trust, Threat = stance.Threat });
        }

        foreach (SideAgreement row in before.Diplomacy.Agreements.Where(row => row.Status == AgreementStatus.Active))
        {
            MatchSeat? keeper = after.Seats.FirstOrDefault(seat => seat.Id == row.Seat);
            MatchSeat? counterpart = after.Seats.FirstOrDefault(seat => seat.Id == row.Counterpart);
            int units = keeper is null || counterpart is null ? 0 : RelationsAttacks.Count(keeper, counterpart, turn);
            if (units > 0)
            {
                result = result.Put(new AgreementAttack(row.Id, turn, units));
            }
        }

        foreach (PostureEntry posture in RelationsPostures.Read(after, turn, playback))
        {
            result = result.Put(posture);
        }

        return result;
    }

    /// <summary>Reads the state of an agreement row as a version.</summary>
    /// <remarks>
    /// <para>Purpose: One reading for the comparison and the record.</para>
    /// <para>When to use: By <see cref="Changed"/>.</para>
    /// <para>Expected outcome: The version of the row in the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="turn">The turn.</param>
    /// <returns>The version.</returns>
    private static AgreementVersion VersionOf(SideAgreement row, int turn) =>
        new(row.Id, turn, row.Status, row.EndTurn, new AgreementIntention(row.Intent, row.Reason)) { Terms = row.Terms, Zone = row.Zone.IsDefault ? [] : row.Zone };
}
