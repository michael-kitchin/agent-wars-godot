using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Views;

/// <summary>Tests the diplomacy part of a human seat's view.</summary>
/// <remarks>
/// <para>Purpose: Proves the state of each agreement, that nothing hidden reaches the view, that closed agreements stay for two turns, that a commander who is out makes an open agreement Lapsed, that an AI seat's view has none, and that a finished match lets nobody write.</para>
/// <para>When to use: Run with the Views tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatDiplomacyTests
{
    /// <summary>The human seat of the cases.</summary>
    private static readonly SeatId Human = new(1);

    /// <summary>The first AI seat.</summary>
    private static readonly SeatId First = new(2);

    /// <summary>The second AI seat.</summary>
    private static readonly SeatId Second = new(3);

    /// <summary>Makes the match: one human and two AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the cases the same start.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: The opening state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Match() => DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);

    /// <summary>Stores an agreement between two seats.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short. The terms, reason and decision are words that must never reach the view.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: The state with the agreement stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="commander">The seat that recorded it.</param>
    /// <param name="partner">The partner.</param>
    /// <param name="status">The status.</param>
    /// <param name="endTurn">The last turn.</param>
    /// <param name="updated">The turn of the last change.</param>
    private static MatchState With(MatchState state, SeatId commander, SeatId partner, AgreementStatus status, int endTurn = 6, int updated = 1) => state with
    {
        Diplomacy = AgreementRecords.Insert(state.Diplomacy, new SideAgreement(0, commander, partner, AgreementKind.NoEntryZone, 1, endTurn)
        {
            Terms = "SECRET-TERMS",
            Reason = "SECRET-REASON",
            Status = status,
            Intent = AgreementIntent.PlanToBreak,
            Against = Second,
            Decision = AgreementDecision.Break,
            DecisionReason = "SECRET-DECISION",
            DecisionTurn = 1,
            UpdatedTurn = updated,
            Zone = [new HexCell(0)],
        }).Diplomacy,
    };

    /// <summary>Each status shows as its own state, and both ways to break show as Broken.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the states of an agreement with a player.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Proposed, Active, Ended and Broken for the two ways to break, and Expired when the last turn has passed, in the order they were recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachStatusShowsAsItsOwnStateInTheOrderRecorded()
    {
        MatchState state = Match() with { TurnNumber = 3 };
        state = With(state, First, Human, AgreementStatus.Proposed);
        state = With(state, Second, Human, AgreementStatus.Active);
        state = With(state, First, Human, AgreementStatus.Ended, updated: 3);
        state = With(state, Second, Human, AgreementStatus.BrokenByThem, updated: 3);
        state = With(state, First, Human, AgreementStatus.BrokenByMe, updated: 3);
        state = With(state, Second, Human, AgreementStatus.Active, endTurn: 2, updated: 3);

        SeatDiplomacy view = SeatDiplomacyProjection.For(state, Human);

        Assert.Equal(
            [AgreementState.Proposed, AgreementState.Active, AgreementState.Ended, AgreementState.Broken, AgreementState.Broken, AgreementState.Expired],
            view.Agreements.Select(row => row.State));
        Assert.Equal([First, Second, First, Second, First, Second], view.Agreements.Select(row => row.Commander));
        Assert.All(view.Agreements, row => Assert.Equal(AgreementKind.NoEntryZone, row.Kind));
        Assert.Equal((1, 6), (view.Agreements[0].StartTurn, view.Agreements[0].EndTurn));
    }

    /// <summary>Nothing hidden reaches the view, and agreements between two AIs are never shown.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the terms, reason, decision, zone and third side are not in the view of the player, in any form.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The JSON of the diplomacy holds none of the secret words, and the agreement between the two AI seats is absent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NothingHiddenReachesTheViewAndAnAgreementBetweenAisIsNeverShown()
    {
        MatchState state = With(With(Match(), First, Human, AgreementStatus.Active), First, Second, AgreementStatus.Active);
        state = state with { Diplomacy = state.Diplomacy with { Drafts = [new MessageDraft(Human, First, "my own draft")] } };

        SeatDiplomacy view = SeatDiplomacyProjection.For(state, Human);
        string json = JsonSerializer.Serialize(view, ViewJson.Options);

        Assert.Single(view.Agreements);
        Assert.DoesNotContain("SECRET", json, StringComparison.Ordinal);
        Assert.Equal(["my own draft"], view.Drafts.Select(draft => draft.Text));
        Assert.True(view.CanWritePublic is false);
        Assert.Equal([First, Second], view.Recipients);
    }

    /// <summary>A closed agreement stays for two turns, and a commander who is out makes an open one Lapsed.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the rule of the ledger for the player's list, and the commander check that the standing rule does not make.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: An agreement that ended on turn 1 shows until turn 3 and is gone on turn 4. An open agreement whose commander is out shows as Lapsed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ClosedAgreementsStayForTwoTurnsAndACommanderWhoIsOutLapsesAnOpenOne()
    {
        MatchState closed = With(Match(), First, Human, AgreementStatus.Ended, endTurn: 1);
        MatchState open = DiplomacyMatches.KnockOut(With(Match(), First, Human, AgreementStatus.Active), First);

        Assert.Single(SeatDiplomacyProjection.For(closed with { TurnNumber = 3 }, Human).Agreements);
        Assert.Empty(SeatDiplomacyProjection.For(closed with { TurnNumber = 4 }, Human).Agreements);
        Assert.Equal([AgreementState.Lapsed], SeatDiplomacyProjection.For(open, Human).Agreements.Select(row => row.State));
    }

    /// <summary>With AI messages off, or when the seat is out, no agreement is listed.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the two conditions on the list.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: An empty list for both, and no recipients for a seat that is out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoAgreementIsListedWithAiMessagesOffOrForASeatThatIsOut()
    {
        MatchState state = With(Match(), First, Human, AgreementStatus.Active);

        SeatDiplomacy off = SeatDiplomacyProjection.For(DiplomacyMatches.With(state, new DiplomacySettings { AiMessages = false }), Human);
        SeatDiplomacy fallen = SeatDiplomacyProjection.For(DiplomacyMatches.KnockOut(state, Human), Human);

        Assert.Empty(off.Agreements);
        Assert.Empty(fallen.Agreements);
        Assert.Empty(fallen.Recipients);
        Assert.False(fallen.CanWritePublic);
    }

    /// <summary>The view of an AI seat has no diplomacy, and a finished match lets nobody write.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that only the view of a human seat is filled in, and that the end of the match empties what a player may do.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The projection for an AI seat holds <see cref="SeatDiplomacy.None"/>. After the end Public is off and there are no recipients and no drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAiViewHasNoDiplomacyAndAFinishedMatchLetsNobodyWrite()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Human, SeatKind.Ai), First, Human, AgreementStatus.Active);
        state = state with { Diplomacy = state.Diplomacy with { Drafts = [new MessageDraft(Human, null, "to all")] } };

        MatchView ai = MatchViewProjection.For(map, state, Second);
        MatchView human = MatchViewProjection.For(map, state, Human);
        SeatDiplomacy ended = SeatDiplomacyProjection.For(state with { Phase = MatchPhase.Ended }, Human);

        Assert.Same(SeatDiplomacy.None, ai.Diplomacy);
        Assert.True(human.Diplomacy.CanWritePublic);
        Assert.Equal([new SeatId(2), Second], human.Diplomacy.Recipients);
        Assert.False(ended.CanWritePublic);
        Assert.Empty(ended.Recipients);
        Assert.Empty(ended.Drafts);
    }

    /// <summary>An agreement that a stand-in made is hidden while the match runs.</summary>
    /// <remarks>
    /// <para>Purpose: What a stand-in records stays unread until the match ends, for its partner too.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: No row while the match runs, and the row after it.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnAgreementOfAStandInIsHiddenUntilTheMatchEnds()
    {
        MatchState state = With(Match(), First, Human, AgreementStatus.Active).WithSeat(First, seat => seat with { IsStandIn = true });

        Assert.Empty(SeatDiplomacyProjection.For(state, Human).Agreements);
        Assert.Single(SeatDiplomacyProjection.For(state with { Phase = MatchPhase.Ended }, Human).Agreements);
    }
}
