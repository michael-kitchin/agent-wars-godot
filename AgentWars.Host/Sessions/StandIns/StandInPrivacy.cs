using System.Collections.Immutable;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Host.Sessions.StandIns;

/// <summary>What the stand-in commander thought for a person, which nobody reads while the match runs.</summary>
/// <remarks>
/// <para>Purpose: A player's seat that the stand-in played holds its notes, stances, postures and reasons for agreements. A person who plays on must not read what the stand-in planned, and a person who competes must not read it either, so every client, an observer included, gets it only when the match has ended.</para>
/// <para>When to use: By the feeds of commander words and relations, before they send.</para>
/// <para>Expected outcome: The records of a seat that belongs to a person are left out until the phase is Ended. What other commanders recorded about an agreement stays, and so do broadcasts, which every seat reads.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class StandInPrivacy
{
    /// <summary>Tells whether the thoughts of a seat stay hidden now.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for every feed.</para>
    /// <para>When to use: For each seat that a feed would read.</para>
    /// <para>Expected outcome: True for a seat that belongs to a person, a stand-in seat or one that returned to its player, while the match runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    public static bool Hides(MatchState state, MatchSeat seat) => state.Phase != MatchPhase.Ended && seat.CountsAsHuman;

    /// <summary>Takes out the records that the stand-in made for a person.</summary>
    /// <remarks>
    /// <para>Purpose: Hides the stances, postures and agreements that a seat of a person recorded, with the versions, verdicts and attacks of those agreements. A person who has the seat back may read the agreements that their own stand-in made, with their versions, verdicts and attacks, and nothing else of what it recorded.</para>
    /// <para>When to use: Each time the relations feed reads the state, for every client.</para>
    /// <para>Expected outcome: The same history when no seat is hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="history">The whole history.</param>
    /// <param name="returned">The seat that the client holds when a person plays it again, or null for a client that reads none of it.</param>
    public static RelationsHistory Visible(MatchState state, RelationsHistory history, SeatId? returned = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(history);
        HashSet<SeatId> hidden = [.. state.Seats.Where(seat => Hides(state, seat)).Select(seat => seat.Id)];
        if (hidden.Count == 0)
        {
            return history;
        }

        // Only a seat that a person plays now may read its own agreements, never one that the stand-in plays.
        bool ownRead = returned is { } own && state.Seats.Any(seat => seat.Id == own && seat.Kind == SeatKind.Human && !seat.IsStandIn);
        HashSet<int> hiddenAgreements = [.. Of(history.Agreements).Where(entry => hidden.Contains(entry.Seat) && !(ownRead && entry.Seat == returned)).Select(entry => entry.Id)];
        return history with
        {
            Stances = [.. Of(history.Stances).Where(entry => !hidden.Contains(entry.Seat))],
            Postures = [.. Of(history.Postures).Where(entry => !hidden.Contains(entry.Seat))],
            Agreements = [.. Of(history.Agreements).Where(entry => !hiddenAgreements.Contains(entry.Id))],
            Versions = [.. Of(history.Versions).Where(entry => !hiddenAgreements.Contains(entry.Id))],
            Verdicts = [.. Of(history.Verdicts).Where(entry => !hiddenAgreements.Contains(entry.Id))],
            Attacks = [.. Of(history.Attacks).Where(entry => !hiddenAgreements.Contains(entry.Id))],
        };
    }

    /// <summary>Reads an array that may be the default one.</summary>
    /// <remarks>
    /// <para>Purpose: A history built by hand may leave an array unset.</para>
    /// <para>When to use: By <see cref="Visible"/>.</para>
    /// <para>Expected outcome: The records, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The record type.</typeparam>
    /// <param name="records">The array.</param>
    private static ImmutableArray<T> Of<T>(ImmutableArray<T> records) => records.IsDefault ? [] : records;
}
