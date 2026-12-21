using AgentWars.Core.State;
using AgentWars.Host.Commanders;
using AgentWars.Host.Sessions;
using AgentWars.Host.Sessions.Battles;

namespace AgentWars.Host.Saving;

/// <summary>Puts the facts of a stored state back into the session's own objects.</summary>
/// <remarks>
/// <para>Purpose: The keeper copies the tallies, the beat notes and the waiting battles out of the session. A session that starts from a stored state needs them back before its first consultation.</para>
/// <para>When to use: Once, when a session is made.</para>
/// <para>Expected outcome: The board starts from each seat's tally, the battle consultations hold the notes of the open battle, and the waiting battles are queued. A state with none of them changes nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SessionRestore
{
    /// <summary>Restores the facts of the match's state.</summary>
    /// <remarks>
    /// <para>Purpose: Seeds the board and restores the notes and the waiting battles.</para>
    /// <para>When to use: In the session's constructor, before any consultation starts.</para>
    /// <para>Expected outcome: See the type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="match">The match, with the state it starts from.</param>
    /// <param name="roster">The roster, whose board is seeded.</param>
    /// <param name="battling">The battle consultations.</param>
    public static void Apply(HostedMatch match, CommanderRoster roster, BattleConsultations battling)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(roster);
        ArgumentNullException.ThrowIfNull(battling);
        MatchState state = match.State;
        foreach (MatchSeat seat in state.Seats.Where(seat => seat.Tally != CommanderTally.Empty))
        {
            roster.Board?.Seed(seat.Id, seat.Tally);
        }

        if (state.Battle is { } battle)
        {
            battling.Restore(battle.Id, state.Seats.Where(seat => !seat.BattleNotes.IsDefaultOrEmpty).ToDictionary(seat => seat.Id, seat => seat.BattleNotes));
        }

        if (state.ConsultBasis is { } basis && basis.Turn == state.TurnNumber)
        {
            match.LastFacts = basis.Seats.IsEmpty ? null : basis.ToFacts();
            if (basis.Battle is { } skips)
            {
                battling.RestoreSkips(skips);
            }
        }

        // The queue of the runner and the notes of the battle hold these from here on, and the state only carries them in a file, as it does in a run that was never loaded.
        match.Adopt(state with { ConsultBasis = null, ChosenBattles = [], Seats = [.. state.Seats.Select(seat => seat.BattleNotes.IsDefaultOrEmpty ? seat : seat with { BattleNotes = [] })] });
        match.Battles.Restore(state.ChosenBattles);
    }
}
