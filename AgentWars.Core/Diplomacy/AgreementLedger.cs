using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>The agreement views of one commander.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildSideAgreementViews</c>.</para>
/// <para>When to use: When the prompt of a commander lists its agreements.</para>
/// <para>Expected outcome: Views in the order of the partners, then of the numbers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementLedger
{
    /// <summary>Builds the views of one commander.</summary>
    /// <remarks>
    /// <para>Purpose: Drops a partner that is not in the match, and a closed agreement more than two turns after its last change.</para>
    /// <para>When to use: When a prompt is built.</para>
    /// <para>Expected outcome: The views, sorted by the partner's seat order and then the number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander.</param>
    /// <param name="turns">The turns of the commander's record.</param>
    /// <param name="zoneToCodes">Turns zone hexes into the codes the prompt shows.</param>
    public static ImmutableArray<AgreementView> Build(MatchState state, SeatId seat, IReadOnlyList<CombatRecordTurn> turns, Func<ImmutableArray<HexCell>, ImmutableArray<string>> zoneToCodes)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(turns);
        ArgumentNullException.ThrowIfNull(zoneToCodes);
        MatchSeat own = state.Seats.First(row => row.Id == seat);
        List<(AgreementView View, int Order)> views = [];
        foreach (SideAgreement row in AgreementRecords.ForSeat(state.Diplomacy, seat))
        {
            if (state.Seats.FirstOrDefault(candidate => candidate.Id == row.Counterpart) is not { } counterpart)
            {
                continue;
            }

            AgreementStanding standing = AgreementRules.Standing(row.Status, row.EndTurn, state.TurnNumber, counterpart.IsActive);
            bool open = AgreementRules.IsOpen(standing);
            if (!open && Math.Max(row.UpdatedTurn, row.EndTurn) < state.TurnNumber - AgreementLimits.RecentlyClosedTurns)
            {
                continue;
            }

            MatchSeat? against = row.Against is { } third ? state.Seats.FirstOrDefault(candidate => candidate.Id == third) : null;
            bool closedByAction = standing is AgreementStanding.Ended or AgreementStanding.BrokenByThem or AgreementStanding.BrokenByMe;
            views.Add((new AgreementView(row.Id, row.Counterpart, counterpart.Code.ToString(), counterpart.Home.DisplayName, row.Kind, row.Terms)
            {
                ZoneCodes = row.Zone.IsDefaultOrEmpty ? [] : zoneToCodes(row.Zone),
                AgainstCode = against?.Code.ToString(),
                AgainstLabel = against?.Home.DisplayName,
                StartTurn = row.StartTurn,
                EndTurn = row.EndTurn,
                Standing = standing,
                ClosedTurn = closedByAction ? row.UpdatedTurn : null,
                GameCloseCause = standing == AgreementStanding.Ended ? AgreementRules.GameCloseCause(row.Reason) : null,
                Intent = row.Intent,
                Decision = row.Decision,
                DecisionReason = row.DecisionReason,
                DecisionTurn = row.DecisionTurn,
                Evidence = open ? AgreementEvidence.Format(own, counterpart, row.StartTurn, turns) : null,
            }, Array.FindIndex([.. state.Seats], candidate => candidate.Id == row.Counterpart)));
        }

        return [.. views.OrderBy(entry => entry.Order).ThenBy(entry => entry.View.Id).Select(entry => entry.View)];
    }
}
