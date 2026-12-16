using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Memories;
using AgentWars.Core.Operations;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Relations;

/// <summary>Tests the history of agreements, stances and postures.</summary>
/// <remarks>
/// <para>Purpose: Checks each record of the history and the changes that find it: a talk, a reply, a knockout, a changed option and an agreement that another replaces.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RelationsRecorderTests
{
    /// <summary>The cell that the operations and campaigns aim at.</summary>
    /// <remarks>
    /// <para>Purpose: Any cell will do for a campaign or an operation.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A fixed cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly HexCell Aim = HexCell.Parse("8140fffffffffff");

    /// <summary>Opens a match with one human and three AI sides.</summary>
    /// <remarks>
    /// <para>Purpose: The state of every case, on its first turn.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: Seat 1 is the human, seats 2 to 4 are AI sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Match() => DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);

    /// <summary>Adds an agreement to a state.</summary>
    /// <remarks>
    /// <para>Purpose: Records an agreement by the rules of the diplomacy, so its id and turns are the game's.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The state with one more row, and the row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="keeper">The seat that records it.</param>
    /// <param name="counterpart">The other side.</param>
    /// <param name="status">The status of the new row.</param>
    private static (MatchState State, SideAgreement Row) Agree(MatchState state, int keeper, int counterpart, AgreementStatus status)
    {
        var row = new SideAgreement(0, new SeatId(keeper), new SeatId(counterpart), AgreementKind.NonAggression, state.TurnNumber, state.TurnNumber + 6) { Terms = "No strikes.", Status = status, Intent = AgreementIntent.Keep, Reason = "Quiet." };
        (MatchDiplomacy diplomacy, SideAgreement stored) = AgreementRecords.Insert(state.Diplomacy, row);
        return (state with { Diplomacy = diplomacy }, stored);
    }

    /// <summary>Gives a seat a posture and the activity that leads it.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the memory that the posture strip reads.</para>
    /// <para>When to use: By the posture cases.</para>
    /// <para>Expected outcome: The state whose seat holds the posture, the campaign and the operations.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="posture">The posture, or null for none stored.</param>
    /// <param name="campaign">The campaign, or null.</param>
    /// <param name="operations">The operations.</param>
    private static MatchState Led(MatchState state, int seat, Posture? posture, Campaign? campaign, params Operation[] operations) =>
        state.WithSeat(new SeatId(seat), own => own with { Memory = own.Memory with { Posture = posture is { } kept ? new StoredPosture(kept, 1) : null, Campaign = campaign, Operations = [.. operations] } });

    /// <summary>Makes a campaign in a phase.</summary>
    /// <remarks>
    /// <para>Purpose: The land campaign that the overland posture leads with.</para>
    /// <para>When to use: By the posture cases.</para>
    /// <para>Expected outcome: A land campaign in the phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="phase">The phase.</param>
    private static Campaign Land(CampaignPhase phase) => new() { Target = Aim, Phase = phase, Source = CampaignSource.Engine, ChosenTurn = 1 };

    /// <summary>Makes an operation.</summary>
    /// <remarks>
    /// <para>Purpose: The sea or air operation that a posture leads with.</para>
    /// <para>When to use: By the posture cases.</para>
    /// <para>Expected outcome: An operation by the method, in the phase.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="method">The method.</param>
    /// <param name="phase">The phase.</param>
    private static Operation Operate(OperationMethod method, OperationPhase phase) =>
        new() { Id = "op-1", Method = method, Objective = Aim, Muster = Aim, Phase = phase, Source = OperationSource.Engine, LaunchedTurn = 1, PhaseTurn = 1 };

    /// <summary>Resolves a turn in the history.</summary>
    /// <remarks>
    /// <para>Purpose: Records the turn that a state ended, with the next state as its result.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The history after the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The state before.</param>
    /// <param name="after">The state after, before its turn number moves.</param>
    /// <param name="playback">The playback, or null.</param>
    private static RelationsHistory Resolve(MatchState before, MatchState after, TurnPlayback? playback = null) =>
        RelationsRecorder.Resolved(before.Relations, before, after with { TurnNumber = before.TurnNumber + 1 }, playback);

    /// <summary>The stances in force when a turn resolves.</summary>
    /// <remarks>
    /// <para>Purpose: The charts draw stances turn by turn, and the match keeps only the latest.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One entry for each stance of an AI side, at the turn that ended, with its scores and the turn it was reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStanceIsRecordedForEveryAiSideAtTheEndOfTheTurn()
    {
        MatchState state = Match();
        state = state with { TurnNumber = 4, Diplomacy = state.Diplomacy with { Stances = [new SideStance(new SeatId(2), new SeatId(1), Stance.Wary, "A reason.", 3) { Trust = 1, Threat = 3 }, new SideStance(new SeatId(3), new SeatId(2), Stance.Friendly, "Another.", 4)] } };

        RelationsHistory history = Resolve(state, state);

        Assert.Equal(
            [new StanceEntry(new SeatId(2), new SeatId(1), 4, Stance.Wary, 3) { Trust = 1, Threat = 3 }, new StanceEntry(new SeatId(3), new SeatId(2), 4, Stance.Friendly, 4)],
            history.Stances);
    }

    /// <summary>A row that appears with a decision.</summary>
    /// <remarks>
    /// <para>Purpose: The first record of an agreement holds its fixed facts, its state and its decision.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One entry, one version and one verdict, at the turn of the change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewAgreementGetsAnEntryAVersionAndAVerdict()
    {
        MatchState before = Match();
        (MatchState after, SideAgreement row) = Agree(before, 2, 3, AgreementStatus.Active);
        after = after with { Diplomacy = after.Diplomacy with { Agreements = [row with { Decision = AgreementDecision.Keep, DecisionReason = "Useful.", DecisionTurn = 1, Against = new SeatId(4) }] } };

        RelationsHistory history = RelationsRecorder.Changed(before.Relations, before, after);

        Assert.Equal([new AgreementEntry(1, new SeatId(2), new SeatId(3), AgreementKind.NonAggression, 1) { Against = new SeatId(4) }], history.Agreements);
        Assert.Equal([new AgreementVersion(1, 1, AgreementStatus.Active, 7, new AgreementIntention(AgreementIntent.Keep, "Quiet.")) { Terms = "No strikes." }], history.Versions);
        Assert.Equal([new AgreementVerdict(1, 1, AgreementDecision.Keep, "Useful.")], history.Verdicts);
    }

    /// <summary>The same state twice.</summary>
    /// <remarks>
    /// <para>Purpose: The recorder is called after every step, so a step that changes no agreement must change nothing.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same history, and a rewrite of the row with the same values adds no version.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnchangedAgreementAddsNothing()
    {
        (MatchState state, SideAgreement row) = Agree(Match(), 2, 3, AgreementStatus.Active);
        RelationsHistory once = RelationsRecorder.Changed(state.Relations, Match(), state);

        RelationsHistory same = RelationsRecorder.Changed(once, state, state);
        MatchState rewritten = state with { Diplomacy = state.Diplomacy with { Agreements = [row with { Zone = [] }] } };
        RelationsHistory again = RelationsRecorder.Changed(once, state, rewritten);

        Assert.Same(once, same);
        Assert.Equal(once.Versions, again.Versions);
    }

    /// <summary>Two changes in turn 1, one in turn 2.</summary>
    /// <remarks>
    /// <para>Purpose: A chart shows the last state of each turn in which an agreement changed.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One version for turn 1, with the last status, and a second for turn 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAgreementThatChangesTwiceInOneTurnKeepsTheLastStateOfTheTurn()
    {
        MatchState start = Match();
        (MatchState proposed, SideAgreement row) = Agree(start, 2, 3, AgreementStatus.Proposed);
        MatchState active = proposed with { Diplomacy = proposed.Diplomacy with { Agreements = [row with { Status = AgreementStatus.Active }] } };
        MatchState broken = active with { Diplomacy = active.Diplomacy with { Agreements = [row with { Status = AgreementStatus.BrokenByMe, Reason = "They struck." }] } };
        RelationsHistory history = RelationsRecorder.Changed(start.Relations, start, proposed);
        history = RelationsRecorder.Changed(history, proposed, active);
        history = RelationsRecorder.Changed(history, active, broken);
        MatchState later = broken with { TurnNumber = 2 };
        MatchState ended = later with { Diplomacy = later.Diplomacy with { Agreements = [row with { Status = AgreementStatus.Ended, Reason = "Over." }] } };

        history = RelationsRecorder.Changed(history, later, ended);

        Assert.Equal([(1, AgreementStatus.BrokenByMe), (2, AgreementStatus.Ended)], history.Versions.Select(version => (version.TurnNumber, version.Status)));
        Assert.Single(history.Agreements);
    }

    /// <summary>A side goes out while a joint action is aimed at it.</summary>
    /// <remarks>
    /// <para>Purpose: The change comes from the game and not from a talk, and the history finds it by comparing the rows.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An ended version of the turn. A knockout that only makes an agreement lapse adds nothing, because that is worked out on read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockoutThatClosesAnAgreementIsRecorded()
    {
        (MatchState state, SideAgreement row) = Agree(Match(), 2, 3, AgreementStatus.Active);
        state = state with { Diplomacy = state.Diplomacy with { Agreements = [row with { Kind = AgreementKind.JointAction, Against = new SeatId(4) }] } };
        RelationsHistory history = RelationsRecorder.Changed(state.Relations, Match(), state);
        MatchState lapsed = KnockoutConsequences.Apply(DiplomacyMatches.KnockOut(state, new SeatId(3)), new SeatId(3));
        MatchState fallen = KnockoutConsequences.Apply(DiplomacyMatches.KnockOut(state, new SeatId(4)), new SeatId(4));

        RelationsHistory unchanged = RelationsRecorder.Changed(history, state, lapsed);
        history = RelationsRecorder.Changed(history, state, fallen);

        Assert.Equal(AgreementStatus.Ended, history.Versions[^1].Status);
        Assert.Equal(state.TurnNumber, history.Versions[^1].TurnNumber);
        Assert.Single(unchanged.Versions);
    }

    /// <summary>An option that no longer allows the kind.</summary>
    /// <remarks>
    /// <para>Purpose: A change of options closes agreements, and the history finds that too.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An ended version of the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChangedOptionThatClosesAnAgreementIsRecorded()
    {
        (MatchState state, _) = Agree(Match(), 2, 3, AgreementStatus.Active);
        RelationsHistory history = RelationsRecorder.Changed(state.Relations, Match(), state);
        var choice = new DiplomacyChoice(state.Settings.Diplomacy.AiMessages, state.Settings.Diplomacy.Agreements with { NonAggression = AgreementAllowance.Off });

        MatchState changed = DiplomacyOptionChange.Apply(state, choice);
        history = RelationsRecorder.Changed(history, state, changed);

        Assert.Equal(AgreementStatus.Ended, history.Versions[^1].Status);
    }

    /// <summary>The game closes an older agreement of the same kind.</summary>
    /// <remarks>
    /// <para>Purpose: Replacement is a change of a row like any other.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An ended version with the reason of the replacement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAgreementThatAnotherReplacesIsRecordedAsEnded()
    {
        (MatchState state, SideAgreement row) = Agree(Match(), 2, 3, AgreementStatus.Active);
        RelationsHistory history = RelationsRecorder.Changed(state.Relations, Match(), state);
        (MatchDiplomacy closed, bool changed) = AgreementGameClose.End(state.Diplomacy, row, state.TurnNumber, AgreementCloseCause.Replaced);

        history = RelationsRecorder.Changed(history, state, state with { Diplomacy = closed });

        Assert.True(changed);
        Assert.Equal(AgreementStatus.Ended, history.Versions[^1].Status);
        Assert.Equal(AgreementGameClose.Reason(AgreementCloseCause.Replaced), history.Versions[^1].Intention.Reason);
    }

    /// <summary>The keeper destroyed units of the counterpart by fire.</summary>
    /// <remarks>
    /// <para>Purpose: A breach is an attack that the keeper made, and close combat cannot say who began it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One attack of two units for the active agreement, none for a proposed one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AttacksOnTheCounterpartAreCountedOnlyUnderAnActiveAgreement()
    {
        MatchState state = Match();
        Owner keeper = Owner.Of(new SeatId(2));
        Owner other = Owner.Of(new SeatId(3));
        LostUnit Lost(Owner owner, params Owner[] by) => new(UnitType.Infantry, "Infantry", null, new LossAttribution(owner, null, [.. by], []));
        PlayerLossSummary losses = PlayerLossSummary.Empty with
        {
            Ranged = [Lost(other, keeper), Lost(Owner.Of(new SeatId(4)), keeper)],
            AirStrike = [Lost(other, keeper)],
            Melee = [Lost(other, keeper)],
            MissileStrike = [Lost(other, Owner.Of(new SeatId(4)))],
        };
        MatchState after = state.WithSeat(new SeatId(2), own => own with { Memory = own.Memory with { TurnNotes = [new TurnNote(1, null) { EnemyLossJson = LossSummaryJson.Write(losses) }] } });
        (MatchState active, _) = Agree(state, 2, 3, AgreementStatus.Active);
        (MatchState proposed, _) = Agree(state, 2, 3, AgreementStatus.Proposed);

        RelationsHistory under = Resolve(active, after with { Diplomacy = active.Diplomacy });
        RelationsHistory none = Resolve(proposed, after with { Diplomacy = proposed.Diplomacy });

        Assert.Equal([new AgreementAttack(1, 1, 2)], under.Attacks);
        Assert.Empty(none.Attacks);
    }

    /// <summary>Overland, maritime, blitz and strangle, each acting.</summary>
    /// <remarks>
    /// <para>Purpose: The posture strip shows whether the activity that a posture leads actually ran.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Acting for each: a land campaign in its assault, a sea operation in transit, an air operation, and a missile launched in the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachPostureRecordsWhetherItsLeadActivityRan()
    {
        MatchState state = Led(Match(), 2, Posture.Overland, Land(CampaignPhase.Assault));
        state = Led(state, 3, Posture.Maritime, null, Operate(OperationMethod.Sea, OperationPhase.Transit));
        state = Led(state, 4, Posture.Blitz, null, Operate(OperationMethod.Air, OperationPhase.Muster));
        var launched = new TurnPlayback(1) { Launches = [new PlaybackLaunch(Owner.Of(new SeatId(2)), null, Aim)] };

        RelationsHistory history = Resolve(state, state, launched);
        RelationsHistory strangling = Resolve(Led(Match(), 2, Posture.Strangle, null), Led(Match(), 2, Posture.Strangle, null), launched);

        Assert.Equal(
            [new PostureEntry(new SeatId(2), 1, Posture.Overland, true, true), new PostureEntry(new SeatId(3), 1, Posture.Maritime, true, true), new PostureEntry(new SeatId(4), 1, Posture.Blitz, true, true)],
            history.Postures);
        Assert.True(strangling.Postures.Single(entry => entry.Seat == new SeatId(2)).Acting);
    }

    /// <summary>The same postures, idle.</summary>
    /// <remarks>
    /// <para>Purpose: A posture that is declared and not acted on is shown as idle.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Acting is false for a campaign still assembling, a sea operation still mustering, no air operation, and no missile launched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachPostureRecordsWhenItsLeadActivityDidNotRun()
    {
        MatchState state = Led(Match(), 2, Posture.Overland, Land(CampaignPhase.Assemble));
        state = Led(state, 3, Posture.Maritime, null, Operate(OperationMethod.Sea, OperationPhase.Muster));
        state = Led(state, 4, Posture.Blitz, null, Operate(OperationMethod.Sea, OperationPhase.Transit));

        RelationsHistory history = Resolve(state, state);
        RelationsHistory strangling = Resolve(Led(Match(), 2, Posture.Strangle, null), Led(Match(), 2, Posture.Strangle, null), new TurnPlayback(1) { Launches = [new PlaybackLaunch(Owner.Of(new SeatId(3)), null, Aim)] });

        Assert.Equal([false, false, false], history.Postures.Select(entry => entry.Acting));
        Assert.All(history.Postures, entry => Assert.True(entry.Declared));
        Assert.False(strangling.Postures.Single(entry => entry.Seat == new SeatId(2)).Acting);
    }

    /// <summary>A seat with no stored posture.</summary>
    /// <remarks>
    /// <para>Purpose: The reference reports the default and says it was not declared.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Overland, not declared, not acting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASideThatDeclaredNothingIsOnTheDefaultPosture()
    {
        MatchState state = Match();

        RelationsHistory history = Resolve(state, state);

        PostureEntry entry = history.Postures.Single(posture => posture.Seat == new SeatId(2));
        Assert.Equal((Postures.Default, false, false), (entry.Posture, entry.Declared, entry.Acting));
    }

    /// <summary>A seat knocked out and the human seat.</summary>
    /// <remarks>
    /// <para>Purpose: Only the AI sides still in the match are on the posture strip.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Entries for the two sides that are still in, and none for seat 1 or the side that is out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASideThatIsOutAndAHumanGetNoPosture()
    {
        MatchState before = Match();
        MatchState after = DiplomacyMatches.KnockOut(before, new SeatId(3));

        RelationsHistory history = Resolve(before, after);

        Assert.Equal([2, 4], history.Postures.Select(entry => entry.Seat.Number));
    }

    /// <summary>The same turn recorded again.</summary>
    /// <remarks>
    /// <para>Purpose: The recorder runs after each step, so the same change must not add a second record.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same records, in the same order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RecordingATurnTwiceChangesNothing()
    {
        (MatchState state, SideAgreement row) = Agree(Match(), 2, 3, AgreementStatus.Active);
        state = state with { Diplomacy = state.Diplomacy with { Stances = [new SideStance(new SeatId(2), new SeatId(3), Stance.Cordial, "Fine.", 1)] } };
        RelationsHistory once = Resolve(state, state with { Diplomacy = state.Diplomacy with { Agreements = [row with { Status = AgreementStatus.Ended }] } });

        RelationsHistory twice = RelationsRecorder.Resolved(once, state, state with { TurnNumber = 2, Diplomacy = state.Diplomacy with { Agreements = [row with { Status = AgreementStatus.Ended }] } }, null);

        Assert.Null(StateWalker.FirstDifference(once, twice));
    }

    /// <summary>Tests that a match opens with a turn-0 posture for each active AI side.</summary>
    /// <remarks>
    /// <para>Purpose: The first column of the posture strip then shows the default posture.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One undeclared default entry for each AI seat and none for the human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OpenedRecordsTheDefaultPostureOfEachAiSideAtTurnZero()
    {
        RelationsHistory history = RelationsRecorder.Opened(RelationsHistory.Empty, Match());

        Assert.Equal([2, 3, 4], history.Postures.Select(entry => entry.Seat.Number));
        Assert.All(history.Postures, entry => Assert.Equal((0, Postures.Default, false), (entry.TurnNumber, entry.Posture, entry.Declared)));
    }
}
