using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Campaign;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Campaigns;

/// <summary>Finds the seats a commander has a pact with, and the other seats still playing.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>campaignPactPartners.ts</c>. A pact partner is a side with which the commander itself recorded a non-aggression pact or a ceasefire that is active on this turn, while agreements are in play.</para>
/// <para>When to use: When the campaign finds its cities and its last enemy.</para>
/// <para>Expected outcome: Sets of seats.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CampaignPactPartners
{
    /// <summary>The partners of a seat, with the talk stage named by the caller.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller that knows the talk stage is off get no partners, as the reference does when its talk switch is set.</para>
    /// <para>When to use: By a caller that holds the consultation's settings. Others use the two-argument form, which assumes talk is on.</para>
    /// <para>Expected outcome: The same set as the two-argument form when talk is on, and an empty set when it is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat whose own agreements count.</param>
    /// <param name="talkEnabled">Whether the talk stage is on.</param>
    public static IReadOnlySet<SeatId> PartnersOf(MatchState state, SeatId seat, bool talkEnabled)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Reading the pact partners of {0}", seat);
        if (!DiplomacyGates.AgreementsEnabled(state, talkEnabled))
        {
            return ImmutableHashSet<SeatId>.Empty;
        }

        IReadOnlySet<SeatId> active = ActiveOthers(state, seat);
        return CommanderDiplomacy.For(state, seat).Agreements
            .Where(row => AgreementNames.PactKinds.Contains(row.Kind) && AgreementRules.Standing(row.Status, row.EndTurn, state.TurnNumber, active.Contains(row.Counterpart)) == AgreementStanding.Active)
            .Select(row => row.Counterpart)
            .ToImmutableHashSet();
    }

    /// <summary>Gives the seats with an active pact with a commander.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>readPactPartnerSeatIdsForState</c> and <c>pactPartnerSeatIdsFrom</c>. The agreements that count are the commander's own, of a pact kind, whose standing on the state's turn is active, with a partner that is still in the match. An agreement that only the other side recorded does not count. Nothing counts while agreements are not in play. This form takes talk to be on, and the three-argument form lets the caller turn it off.</para>
    /// <para>When to use: Once for each consultation.</para>
    /// <para>Expected outcome: The partners' seats, or an empty set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    public static IReadOnlySet<SeatId> PartnersOf(MatchState state, SeatId seat) => PartnersOf(state, seat, true);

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
    /// <para>When to use: When a target the engine chose may need the commander's own choice instead, and for the operations and stranded units of a campaign.</para>
    /// <para>Expected outcome: True when the holder of the hex, as the commander knows it, is a pact partner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">What the commander knows.</param>
    /// <param name="target">The hex of the city.</param>
    public static bool HeldByPartner(CommanderView view, HexCell target)
    {
        ArgumentNullException.ThrowIfNull(view);
        return HeldByPartner(view.State, view.Seat, CampaignObjectiveSection.HolderOf(view, target));
    }

    /// <summary>Tells whether a city's holder is one of a commander's pact partners.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>cityHeldByPactPartner</c> for a holder that the caller already found.</para>
    /// <para>When to use: When the holder is known, such as a city of the campaign's list.</para>
    /// <para>Expected outcome: False when there is no holder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="holder">The holder of the city, or null.</param>
    public static bool HeldByPartner(MatchState state, SeatId seat, SeatId? holder) => holder is { } known && PartnersOf(state, seat).Contains(known);
}
