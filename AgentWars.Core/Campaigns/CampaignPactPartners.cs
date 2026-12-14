using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Campaigns;

/// <summary>Finds the seats a commander has a pact with, and the other seats still playing.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>campaignPactPartners.ts</c>. Side agreements are not ported yet, so no seat is a pact partner. Agreements fill <see cref="PartnersOf"/> once they are ported.</para>
/// <para>When to use: When the campaign finds its cities and its last enemy.</para>
/// <para>Expected outcome: Sets of seats.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignPactPartners
{
    /// <summary>Gives the seats with an active pact with a commander.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>readPactPartnerSeatIdsForState</c>. Always empty until agreements are ported.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: An empty set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    public static IReadOnlySet<SeatId> PartnersOf(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Reading the pact partners of {0}", seat);
        return ImmutableHashSet<SeatId>.Empty;
    }

    /// <summary>Gives the seats other than the commander's that are still playing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>activeOtherSeatIds</c>.</para>
    /// <para>When to use: When enemies are listed.</para>
    /// <para>Expected outcome: The seats that are not knocked out, without the commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    public static IReadOnlySet<SeatId> ActiveOthers(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Seats.Where(other => other.Id != seat && other.IsActive).Select(other => other.Id).ToImmutableHashSet();
    }

    /// <summary>Tells whether a city is held by a pact partner.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>cityHeldByPactPartner</c>.</para>
    /// <para>When to use: When a target the engine chose may need the commander's own choice instead.</para>
    /// <para>Expected outcome: False until agreements are ported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="holder">The seat that holds the city, if known.</param>
    public static bool HeldByPartner(MatchState state, SeatId seat, SeatId? holder) => holder is { } known && PartnersOf(state, seat).Contains(known);
}
