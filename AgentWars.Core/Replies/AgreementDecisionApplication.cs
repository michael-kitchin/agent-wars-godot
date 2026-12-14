using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Replies;

/// <summary>Stores the decisions about agreements that an orders reply named.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>applySideAgreementDecisions</c> of the reference. A decision counts only for an agreement that the seat holds and that is active now, and only while agreements are in play. The host can turn them off while a consultation is out, and the reply that comes back then changes nothing.</para>
/// <para>When to use: By the application of a reply's choices, after the posture.</para>
/// <para>Expected outcome: The state with each decision stored, and a reason for each entry that was dropped.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class AgreementDecisionApplication
{
    /// <summary>Applies the decisions of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Stores each decision with its reason and the turn.</para>
    /// <para>When to use: By <see cref="ReplyApplication.ApplyChoices"/>.</para>
    /// <para>Expected outcome: The new state and the reasons for dropped entries, in the order of the decisions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state before the decisions.</param>
    /// <param name="seat">The seat that decides.</param>
    /// <param name="decisions">The decisions.</param>
    public static (MatchState State, ImmutableArray<string> Drops) Apply(MatchState state, SeatId seat, IEnumerable<ParsedAgreementDecision> decisions)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(decisions);
        if (!DiplomacyGates.AgreementsEnabled(state, true))
        {
            GameLog.Debug("Dropping the decisions of {0}, because agreements are off", seat);
            return (state, decisions.Any() ? ["agreementDecisions dropped: agreements are off."] : []);
        }

        MatchDiplomacy diplomacy = state.Diplomacy;
        List<string> drops = [];
        foreach (ParsedAgreementDecision decision in decisions)
        {
            SideAgreement? row = AgreementRecords.Find(diplomacy, decision.AgreementId);
            MatchSeat? counterpart = row is null ? null : state.Seats.FirstOrDefault(candidate => candidate.Id == row.Counterpart);
            bool active = row is not null && row.Seat == seat && AgreementRules.Standing(row.Status, row.EndTurn, state.TurnNumber, counterpart?.IsActive ?? false) == AgreementStanding.Active;
            if (!active)
            {
                drops.Add($"agreementDecisions entry dropped: agreement {decision.AgreementId} is not one of your active agreements.");
                continue;
            }

            GameLog.Debug("Storing the decision of {0} on agreement {1}", seat, decision.AgreementId);
            diplomacy = AgreementRecords.SetDecision(diplomacy, decision.AgreementId, decision.Decision, decision.Reason, state.TurnNumber).Diplomacy;
        }

        return (state with { Diplomacy = diplomacy }, [.. drops]);
    }
}
