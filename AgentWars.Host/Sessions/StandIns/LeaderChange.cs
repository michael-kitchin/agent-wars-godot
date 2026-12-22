using AgentWars.Core.Seats;
using AgentWars.Core.Turns;
using AgentWars.Host.Sessions.Battles;

namespace AgentWars.Host.Sessions.StandIns;

/// <summary>Forgets what decided whether a seat's earlier leader was asked, when the seat changes hands in a running match.</summary>
/// <remarks>
/// <para>Purpose: The policy skips a led seat on the facts of the last turn and on the verdict of the open beat. Those were taken for the earlier leader, so a stand-in that takes the seat, or a player who gets it back, must not be skipped on them. A load drops the same entries for a seat that changes hands.</para>
/// <para>When to use: Where a stand-in takes a seat and where its player gets it back.</para>
/// <para>Expected outcome: The seat has no entry in the match's last facts and is in no skipped list of the open beat, so the next evaluation asks it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LeaderChange
{
    /// <summary>Drops the seat's entry from both live places.</summary>
    /// <param name="match">The match, which holds the last facts.</param>
    /// <param name="battling">The battle consultations, which hold the beat's verdict.</param>
    /// <param name="seat">The seat that changes hands.</param>
    public static void Forget(HostedMatch match, BattleConsultations battling, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(battling);
        match.LastFacts = Without(match.LastFacts, seat);
        battling.Unskip(seat);
    }

    /// <summary>Gives the facts without the seat's own entries, so that the seat counts as idle and is asked.</summary>
    /// <param name="facts">The facts of the last turn, or null.</param>
    /// <param name="seat">The seat.</param>
    internal static TurnFacts? Without(TurnFacts? facts, SeatId seat) => facts is null ? null : facts with
    {
        Combatants = facts.Combatants.Remove(seat),
        RemovedBySeat = facts.RemovedBySeat.Remove(seat),
        Marched = facts.Marched.Remove(seat),
        Observed = facts.Observed.Remove(seat),
    };
}
