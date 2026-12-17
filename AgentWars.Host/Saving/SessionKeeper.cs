using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Host.Commanders;
using AgentWars.Host.Sessions;
using AgentWars.Host.Sessions.Battles;

namespace AgentWars.Host.Saving;

/// <summary>Writes the match, with the facts that only the session knows.</summary>
/// <remarks>
/// <para>Purpose: The model settings live in the commander roster, the tallies on the status board, the beat notes in the battle consultations and the waiting battles in the battle runner. The keeper copies them into the state just before it is written, and leaves the live state as it is. Every write of the session goes through it.</para>
/// <para>When to use: One for each session. Call <see cref="Keep"/> where the session used to store the state.</para>
/// <para>Expected outcome: The store gets a state that a load can start from. While a turn is held, between its first battle offer and its end, nothing is written.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match that the session plays.</param>
/// <param name="roster">The commanders of the seats.</param>
/// <param name="battling">The battle consultations, which keep the beat notes.</param>
/// <param name="store">Where the state goes.</param>
internal sealed class SessionKeeper(HostedMatch match, CommanderRoster roster, BattleConsultations battling, IMatchStore store)
{
    /// <summary>Gets or sets whether the turn is held for its battle offers.</summary>
    /// <remarks>
    /// <para>Purpose: A file in the middle of a held turn could hold a resolved turn that the recorder never saw, so nothing is written while the flag is set.</para>
    /// <para>When to use: Set by the turn cycle when it holds a turn and when it lets it go.</para>
    /// <para>Expected outcome: False until a turn is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Held { get; set; }

    /// <summary>Writes the match as it is now.</summary>
    /// <remarks>
    /// <para>Purpose: Hands the store the live state with the session's own facts copied in.</para>
    /// <para>When to use: After a change that a load should find, and never while a turn is held.</para>
    /// <para>Expected outcome: The store holds the newest state. A held turn writes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Keep()
    {
        if (Held)
        {
            GameLog.Debug("The match is not written while its turn is held");
            return;
        }

        store.Store(Build(match.State));
    }

    /// <summary>Copies the session's own facts into a state.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the state that is written.</para>
    /// <para>When to use: By <see cref="Keep"/>.</para>
    /// <para>Expected outcome: A state whose seats hold their commander settings, tallies and battle notes, and that names the waiting battles. A seat that the roster does not know keeps what the state holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The live state.</param>
    private MatchState Build(MatchState state)
    {
        ImmutableArray<MatchSeat>.Builder seats = ImmutableArray.CreateBuilder<MatchSeat>(state.Seats.Length);
        foreach (MatchSeat seat in state.Seats)
        {
            MatchSeat kept = seat with { BattleNotes = battling.NotesOf(seat.Id) };
            if (roster.Knows(seat.Id))
            {
                kept = kept with { Commander = roster.SettingsOf(seat.Id), Tally = roster.Board?.TallyOf(seat.Id) ?? seat.Tally };
            }

            seats.Add(kept);
        }

        return state with { Seats = seats.MoveToImmutable(), ChosenBattles = match.Battles.Chosen };
    }
}
