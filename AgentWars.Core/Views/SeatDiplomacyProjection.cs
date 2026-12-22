using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Views;

/// <summary>Reads the diplomacy part of a human seat's view.</summary>
/// <remarks>
/// <para>Purpose: Decides, from the state, whom the seat may write to, what drafts it holds, and which agreements an AI has recorded with it.</para>
/// <para>When to use: By the view projection, for a human seat.</para>
/// <para>Expected outcome: A <see cref="SeatDiplomacy"/>. Once the match has ended nobody may write, so Public is off and there are no recipients and no drafts.</para>
/// <para>Exceptions: An argument null exception when the state is missing.</para>
/// </remarks>
public static class SeatDiplomacyProjection
{
    /// <summary>Reads the diplomacy of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Agreements are listed in the order they were recorded, only while AI messages are on and the seat is in the match, and closed ones stay for two turns by the rule of the ledger. A commander that is out makes an open agreement Lapsed, because the standing rule looks only at the partner.</para>
    /// <para>When to use: When the view of a human seat is projected.</para>
    /// <para>Expected outcome: The seat's diplomacy.</para>
    /// <para>Exceptions: An argument null exception when the state is missing.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The human seat.</param>
    public static SeatDiplomacy For(MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Trace("Reading the diplomacy of {0}", seat);
        bool ended = state.Phase == MatchPhase.Ended;
        return new SeatDiplomacy(
            !ended && MessageAudience.MayWriteTo(state, seat, null),
            ended ? [] : MessageAudience.Recipients(state, seat),
            ended ? [] : MessageRules.DraftsOf(state.Diplomacy, seat),
            Agreements(state, seat));
    }

    /// <summary>Lists the agreements that an AI recorded with a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the player's list to what the player may know.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: Empty while AI messages are off or the seat is out. An agreement between two AIs is never listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The human seat.</param>
    private static ImmutableArray<AgreementWithYou> Agreements(MatchState state, SeatId seat)
    {
        MatchSeat? own = state.Seats.FirstOrDefault(candidate => candidate.Id == seat);
        if (own is not { IsActive: true } || !DiplomacyGates.AiMessagesEnabled(state, true))
        {
            return [];
        }

        List<AgreementWithYou> rows = [];
        foreach (SideAgreement row in state.Diplomacy.Agreements.Where(agreement => agreement.Counterpart == seat).OrderBy(agreement => agreement.Id))
        {
            MatchSeat? commander = state.Seats.FirstOrDefault(candidate => candidate.Id == row.Seat);
            if (commander is not { Kind: SeatKind.Ai } || (commander.IsStandIn && state.Phase != MatchPhase.Ended))
            {
                continue;
            }

            AgreementStanding standing = AgreementRules.Standing(row.Status, row.EndTurn, state.TurnNumber, own.IsActive);
            if (AgreementRules.IsOpen(standing) && !commander.IsActive)
            {
                standing = AgreementStanding.Lapsed;
            }

            if (!AgreementRules.IsOpen(standing) && Math.Max(row.UpdatedTurn, row.EndTurn) < state.TurnNumber - AgreementLimits.RecentlyClosedTurns)
            {
                continue;
            }

            rows.Add(new AgreementWithYou(row.Seat, row.Kind, row.StartTurn, row.EndTurn, StateOf(standing)));
        }

        return [.. rows];
    }

    /// <summary>Folds a standing into the state a player sees.</summary>
    /// <remarks>
    /// <para>Purpose: Both ways to break an agreement look the same to the player.</para>
    /// <para>When to use: By <see cref="Agreements"/>.</para>
    /// <para>Expected outcome: One state for each standing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="standing">The standing.</param>
    private static AgreementState StateOf(AgreementStanding standing) => standing switch
    {
        AgreementStanding.Proposed => AgreementState.Proposed,
        AgreementStanding.Active => AgreementState.Active,
        AgreementStanding.Ended => AgreementState.Ended,
        AgreementStanding.BrokenByThem or AgreementStanding.BrokenByMe => AgreementState.Broken,
        AgreementStanding.Expired => AgreementState.Expired,
        _ => AgreementState.Lapsed,
    };
}
