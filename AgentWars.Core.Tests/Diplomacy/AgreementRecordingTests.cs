using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Geometry;
using AgentWars.Core.Randomness;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks how the agreements of one reply are recorded.</summary>
/// <remarks>
/// <para>Purpose: Checks how the agreements of one reply are recorded.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cases of <c>sideAgreementTalkPersistence.test.ts</c> with the draw checks.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AgreementRecordingTests
{
    /// <summary>A new active agreement is stored from the step turn and recorded as new.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of <c>sideAgreementTalkPersistence.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One stored agreement from turn 5 to turn 8, active, with one change that has no previous status.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ANewActiveAgreementIsStoredFromTheStepTurnAndRecordedAsNew()
    {
        var talk = new RecordingTalk();

        AgreementRecordResult result = talk.Persist([RecordingTalk.Entry()]);

        Assert.Equal([1, 0], [result.StoredCount, result.DroppedCount]);
        SideAgreement row = Assert.Single(talk.Rows());
        Assert.Equal([5, 8, AgreementStatus.Active], [row.StartTurn, row.EndTurn, (object)row.Status]);
        Assert.Null(Assert.Single(talk.Recorded).PreviousStatus);
    }

    /// <summary>A new agreement that starts closed, with a side that left, or with a bad zone is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Three drops with nothing recorded, then a zone with a good code is stored with its cell.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ANewAgreementThatStartsClosedWithASideThatLeftOrWithABadZoneIsDropped()
    {
        var talk = new RecordingTalk();
        talk.KnockOut(RecordingTalk.Human);

        AgreementRecordResult out3 = talk.Persist([RecordingTalk.Entry() with { Status = AgreementStatus.Ended }, RecordingTalk.Entry() with { With = RecordingTalk.Human }, RecordingTalk.Entry() with { Kind = AgreementKind.NoEntryZone, ZoneCodes = ["!!"] }]);
        Assert.Equal([0, 3], [out3.StoredCount, out3.DroppedCount]);
        Assert.Empty(out3.NotRecorded);

        (HexCell first, _) = RecordingTalk.Cells();
        Assert.Equal(1, talk.Persist([RecordingTalk.Entry() with { Kind = AgreementKind.NoEntryZone, ZoneCodes = [talk.Codes.Code(first)] }]).StoredCount);
        Assert.Equal([first], Assert.Single(talk.Rows()).Zone);
    }

    /// <summary>An open agreement past the per-side limit is dropped, counting those stored earlier.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Four fit, then one more fits and one is dropped, and five are stored.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnOpenAgreementPastThePerSideLimitIsDroppedCountingThoseStoredEarlier()
    {
        var talk = new RecordingTalk();
        int first = AgreementLimits.MaxOpenPerSide - 1;

        AgreementRecordResult early = talk.Persist(RecordingTalk.Distinct(first));
        Assert.Equal([first, 0], [early.StoredCount, early.DroppedCount]);

        AgreementRecordResult late = talk.Persist([RecordingTalk.Entry() with { Terms = "Last." }, RecordingTalk.Entry() with { Terms = "Over." }]);
        Assert.Equal([1, 1], [late.StoredCount, late.DroppedCount]);
        Assert.Equal(AgreementLimits.MaxOpenPerSide, talk.Rows().Length);
    }

    /// <summary>A new entry that repeats an open agreement updates it and adds no copy.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One row with the same start turn, the later end turn and the new reason, and two changes recorded.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ANewEntryThatRepeatsAnOpenAgreementUpdatesItAndAddsNoCopy()
    {
        var talk = new RecordingTalk();
        talk.Persist([RecordingTalk.Entry()]);

        AgreementRecordResult result = talk.Persist([RecordingTalk.Entry() with { Terms = "NO STRIKES.", EndTurn = 9, Reason = "Again." }]);

        Assert.Equal([1, 0], [result.StoredCount, result.DroppedCount]);
        SideAgreement row = Assert.Single(talk.Rows());
        Assert.Equal([5, 9, "Again."], [row.StartTurn, row.EndTurn, (object)row.Reason]);
        Assert.Equal(2, talk.Recorded.Count);
    }

    /// <summary>Repeating an active deal as proposed keeps it active, and a repeat in the same reply adds no copy.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The status stays active, and two equal entries in one reply make two stored entries of one agreement.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void RepeatingAnActiveDealAsProposedKeepsItActiveAndARepeatInTheSameReplyAddsNoCopy()
    {
        var talk = new RecordingTalk();
        talk.Persist([RecordingTalk.Entry()]);
        talk.Persist([RecordingTalk.Entry() with { Status = AgreementStatus.Proposed }]);
        Assert.Equal(AgreementStatus.Active, talk.Rows()[0].Status);

        AgreementRecordResult result = talk.Persist([RecordingTalk.Entry() with { Terms = "Fresh." }, RecordingTalk.Entry() with { Terms = "Fresh." }]);

        Assert.Equal([2, 0], [result.StoredCount, result.DroppedCount]);
        Assert.Equal(2, talk.Rows().Length);
    }

    /// <summary>A proposal repeated as active is upgraded once, and an active deal sent by number as proposed stays active.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sixth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The status becomes active with the proposed status recorded as previous, and a later proposal by number changes nothing.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AProposalRepeatedAsActiveIsUpgradedOnceAndAnActiveDealSentByIdAsProposedStaysActive()
    {
        var talk = new RecordingTalk();
        talk.Persist([RecordingTalk.Entry() with { Status = AgreementStatus.Proposed }]);

        AgreementRecordResult upgraded = talk.Persist([RecordingTalk.Entry() with { Status = AgreementStatus.Active }]);

        Assert.Equal([1, 0], [upgraded.StoredCount, upgraded.DroppedCount]);
        SideAgreement row = Assert.Single(talk.Rows());
        Assert.Equal(AgreementStatus.Active, row.Status);
        Assert.Equal(AgreementStatus.Proposed, talk.Recorded[^1].PreviousStatus);
        talk.Persist([RecordingTalk.Entry() with { Id = row.Id, Status = AgreementStatus.Proposed }]);
        Assert.Equal(AgreementStatus.Active, Assert.Single(talk.Rows()).Status);
    }

    /// <summary>A repeat is still applied at the open limit, and not when its other side has left.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the seventh case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The repeat of a full list is stored without a new row, and with the partner out it is dropped.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARepeatIsStillAppliedAtTheOpenLimitAndNotWhenItsOtherSideHasLeft()
    {
        var talk = new RecordingTalk();
        talk.Persist(RecordingTalk.Distinct(AgreementLimits.MaxOpenPerSide));

        AgreementRecordResult again = talk.Persist([RecordingTalk.Entry() with { Terms = "Term 2.", Reason = "Still." }]);
        Assert.Equal([1, 0], [again.StoredCount, again.DroppedCount]);
        Assert.Equal(AgreementLimits.MaxOpenPerSide, talk.Rows().Length);

        talk.KnockOut(RecordingTalk.Other);
        AgreementRecordResult gone = talk.Persist([RecordingTalk.Entry() with { Terms = "Term 1." }]);
        Assert.Equal([0, 1], [gone.StoredCount, gone.DroppedCount]);
        Assert.Empty(gone.NotRecorded);
    }

    /// <summary>A no-entry zone repeated with the same hexes is one agreement.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the eighth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One row after two equal zone entries.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ANoEntryZoneRepeatedWithTheSameHexesIsOneAgreement()
    {
        var talk = new RecordingTalk();
        (HexCell first, _) = RecordingTalk.Cells();
        OfferedAgreement zone = RecordingTalk.Entry() with { Kind = AgreementKind.NoEntryZone, ZoneCodes = [talk.Codes.Code(first)] };

        talk.Persist([zone]);
        talk.Persist([zone]);

        Assert.Single(talk.Rows());
    }

    /// <summary>A different kind or terms is a separate agreement, and a closing status on a new entry is still dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the ninth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two more agreements are stored, a broken one is dropped, and three rows stay.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ADifferentKindOrTermsIsASeparateAgreementAndAClosingStatusOnANewEntryIsDropped()
    {
        var talk = new RecordingTalk();
        talk.Persist([RecordingTalk.Entry()]);

        AgreementRecordResult separate = talk.Persist([RecordingTalk.Entry() with { Kind = AgreementKind.CeasefireInPlace }, RecordingTalk.Entry() with { Terms = "Other terms." }]);
        Assert.Equal([2, 0], [separate.StoredCount, separate.DroppedCount]);

        AgreementRecordResult closing = talk.Persist([RecordingTalk.Entry() with { Status = AgreementStatus.BrokenByMe }]);
        Assert.Equal([0, 1], [closing.StoredCount, closing.DroppedCount]);
        Assert.Equal(3, talk.Rows().Length);
    }

    /// <summary>An end turn far away is cut to the start plus nine.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the tenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The stored end turn is 14.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnEndTurnFarAwayIsCutToTheStartPlusNine()
    {
        var talk = new RecordingTalk();

        talk.Persist([RecordingTalk.Entry() with { EndTurn = 35 }]);

        Assert.Equal(14, talk.Rows()[0].EndTurn);
    }

    /// <summary>A change is stored and recorded once, and the same change again writes nothing new.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the eleventh case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Two changes in all, the second with the proposed status before, and the stored status active.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AChangeIsStoredAndRecordedOnceAndTheSameChangeAgainWritesNothingNew()
    {
        var talk = new RecordingTalk();
        talk.Persist([RecordingTalk.Entry() with { Status = AgreementStatus.Proposed }]);
        int id = talk.Rows()[0].Id;

        AgreementRecordResult changed = talk.Persist([RecordingTalk.Entry() with { Id = id, Status = AgreementStatus.Active }]);
        Assert.Equal([1, 0], [changed.StoredCount, changed.DroppedCount]);
        Assert.Equal([null, AgreementStatus.Proposed], talk.Recorded.Select(change => change.PreviousStatus));

        talk.Persist([RecordingTalk.Entry() with { Id = id, Status = AgreementStatus.Active }]);
        Assert.Equal(2, talk.Recorded.Count);
        Assert.Equal(AgreementStatus.Active, AgreementRecords.Find(talk.State.Diplomacy, id)!.Status);
    }

    /// <summary>A change naming another side, another kind, another seat, or a closed agreement is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the twelfth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Four drops, and after an agreement ends a later change to active is dropped too.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AChangeNamingAnotherSideAnotherKindAnotherSeatOrAClosedAgreementIsDropped()
    {
        var talk = new RecordingTalk();
        talk.Persist([RecordingTalk.Entry()]);
        int id = talk.Rows()[0].Id;
        (MatchDiplomacy withTheirs, SideAgreement theirs) = AgreementRecords.Insert(talk.State.Diplomacy, new SideAgreement(0, RecordingTalk.Other, RecordingTalk.Own, AgreementKind.NonAggression, 5, 8) { Terms = "x", Status = AgreementStatus.Active, Intent = AgreementIntent.Keep });
        talk.State = talk.State with { Diplomacy = withTheirs };

        AgreementRecordResult dropped = talk.Persist([
            RecordingTalk.Entry() with { Id = id, With = RecordingTalk.Human },
            RecordingTalk.Entry() with { Id = id, Kind = AgreementKind.CeasefireInPlace },
            RecordingTalk.Entry() with { Id = theirs.Id, With = RecordingTalk.Own },
            RecordingTalk.Entry() with { Id = 999 },
        ]);
        Assert.Equal([0, 4], [dropped.StoredCount, dropped.DroppedCount]);

        talk.Persist([RecordingTalk.Entry() with { Id = id, Status = AgreementStatus.Ended }]);
        AgreementRecordResult late = talk.Persist([RecordingTalk.Entry() with { Id = id, Status = AgreementStatus.Active }]);
        Assert.Equal([0, 1], [late.StoredCount, late.DroppedCount]);
    }

    /// <summary>Past the cap one new side is picked, and the other is reported.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourteenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One stored and one dropped, one refusal with the cause over limit and a cap of 1, naming the side that was not stored.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void PastTheCapOneNewSideIsPickedAndTheOtherIsReported()
    {
        var talk = new RecordingTalk();

        AgreementRecordResult result = talk.Persist([RecordingTalk.Entry() with { With = RecordingTalk.Human }, RecordingTalk.Entry()], RecordingTalk.ExclusivePacts);

        Assert.Equal([1, 1], [result.StoredCount, result.DroppedCount]);
        SideAgreement row = Assert.Single(talk.Rows());
        NotRecordedAgreement refused = Assert.Single(result.NotRecorded);
        Assert.Equal([NotRecordedCause.OverLimit, AgreementKind.NonAggression, 1], [refused.Cause, refused.Kind, (object)refused.Cap]);
        Assert.NotEqual(row.Counterpart, refused.Counterpart);
    }

    /// <summary>Under exclusive a newer agreement with the same side replaces the older.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifteenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The older agreement is ended with the fixed reason, and the newer one is active with its terms.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void UnderExclusiveANewerAgreementWithTheSameSideReplacesTheOlder()
    {
        var talk = new RecordingTalk();
        talk.Persist([RecordingTalk.Entry()]);

        talk.Persist([RecordingTalk.Entry() with { Terms = "No strikes on cities." }], RecordingTalk.ExclusivePacts);

        SideAgreement older = talk.Rows()[0];
        SideAgreement newer = talk.Rows()[1];
        Assert.Equal(AgreementStatus.Ended, older.Status);
        Assert.Equal(AgreementGameClose.Reason(AgreementCloseCause.Replaced), older.Reason);
        Assert.Equal(AgreementStatus.Active, newer.Status);
        Assert.Equal("No strikes on cities.", newer.Terms);
    }

    /// <summary>Under exclusive a new side is refused while the slot is taken.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the sixteenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One refusal with the cause over limit, and only the first agreement stays.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void UnderExclusiveANewSideIsRefusedWhileTheSlotIsTaken()
    {
        var talk = new RecordingTalk();
        talk.Persist([RecordingTalk.Entry()]);

        AgreementRecordResult result = talk.Persist([RecordingTalk.Entry() with { With = RecordingTalk.Human }], RecordingTalk.ExclusivePacts);

        Assert.Equal([NotRecordedCause.OverLimit], result.NotRecorded.Select(refused => refused.Cause));
        Assert.Equal(["non_aggression seat3 active"], talk.Lines());
    }

    /// <summary>Fills the room with one side using agreements of another kind.</summary>
    /// <remarks>
    /// <para>Purpose: The per-side limit can refuse an entry that its kind still allows.</para>
    /// <para>When to use: In the cases about which refusals are reported.</para>
    /// <para>Expected outcome: The maximum of open information-sharing agreements with the side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="talk">The talk.</param>
    /// <param name="side">The side.</param>
    private static void FillRoomWith(RecordingTalk talk, SeatId side) =>
        talk.Persist([.. Enumerable.Range(1, AgreementLimits.MaxOpenPerSide).Select(index => RecordingTalk.Entry() with { With = side, Kind = AgreementKind.InformationSharing, Terms = $"Share {index}." })]);

    /// <summary>An entry refused only for room with a side is not reported as a kind limit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the seventeenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Nothing stored, two dropped, and no refusal told to the commander.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnEntryRefusedOnlyForRoomWithASideIsNotReportedAsAKindLimit()
    {
        var talk = new RecordingTalk();
        FillRoomWith(talk, RecordingTalk.Other);
        FillRoomWith(talk, RecordingTalk.Human);

        AgreementRecordResult result = talk.Persist([RecordingTalk.Entry(), RecordingTalk.Entry() with { With = RecordingTalk.Human }], RecordingTalk.ExclusivePacts);

        Assert.Equal([0, 2], [result.StoredCount, result.DroppedCount]);
        Assert.Empty(result.NotRecorded);
    }

    /// <summary>An entry whose kind is full is reported even when its side has no room either.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the eighteenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The one refusal names the human seat with a cap of 1.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnEntryWhoseKindIsFullIsReportedEvenWhenItsSideHasNoRoomEither()
    {
        var talk = new RecordingTalk();
        talk.Persist([RecordingTalk.Entry()]);
        FillRoomWith(talk, RecordingTalk.Human);

        AgreementRecordResult result = talk.Persist([RecordingTalk.Entry() with { With = RecordingTalk.Human }], RecordingTalk.ExclusivePacts);

        Assert.Equal([new NotRecordedAgreement(NotRecordedCause.OverLimit, AgreementKind.NonAggression, RecordingTalk.Human, 1)], result.NotRecorded);
    }

    /// <summary>Under unlimited two agreements with one side both stay open.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the nineteenth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both lines are active.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void UnderUnlimitedTwoAgreementsWithOneSideBothStayOpen()
    {
        var talk = new RecordingTalk();
        talk.Persist([RecordingTalk.Entry()]);

        talk.Persist([RecordingTalk.Entry() with { Terms = "Other terms." }], RecordingTalk.LimitsFor(AgreementOptionsText.UnlimitedOptions));

        Assert.Equal(["non_aggression seat3 active", "non_aggression seat3 active"], talk.Lines());
    }

    /// <summary>A replacement fits at the per-side limit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the twentieth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One stored, none dropped, five active agreements, and the first one ended.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AReplacementFitsAtThePerSideLimit()
    {
        var talk = new RecordingTalk();
        talk.Persist([RecordingTalk.Entry(), .. Enumerable.Range(1, AgreementLimits.MaxOpenPerSide - 1).Select(index => RecordingTalk.Entry() with { Kind = AgreementKind.InformationSharing, Terms = $"Share {index}." })]);

        AgreementRecordResult result = talk.Persist([RecordingTalk.Entry() with { Terms = "Newer pact." }], RecordingTalk.ExclusivePacts);

        Assert.Equal([1, 0], [result.StoredCount, result.DroppedCount]);
        Assert.Equal(AgreementLimits.MaxOpenPerSide, talk.Rows().Count(row => row.Status == AgreementStatus.Active));
        Assert.Equal(AgreementStatus.Ended, talk.Rows()[0].Status);
    }

    /// <summary>The reply records as many agreements as the limits allow, whatever the draw.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the twenty-first case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With either end of the draw, the pact with the full side is refused and the other two are stored.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheReplyRecordsAsManyAgreementsAsTheLimitsAllowWhateverTheDraw()
    {
        foreach (double draw in new[] { 0, 0.99 })
        {
            var talk = new RecordingTalk();
            talk.Persist([.. Enumerable.Range(1, AgreementLimits.MaxOpenPerSide - 1).Select(index => RecordingTalk.Entry() with { Kind = AgreementKind.InformationSharing, Terms = $"Share {index}." })]);

            AgreementRecordResult result = talk.Persist([RecordingTalk.Entry() with { Kind = AgreementKind.InformationSharing, Terms = "Last." }, RecordingTalk.Entry(), RecordingTalk.Entry() with { With = RecordingTalk.Human }], RecordingTalk.ExclusivePacts, new CountingSources(draw));

            Assert.Equal([(AgreementKind.NonAggression, RecordingTalk.Other)], result.NotRecorded.Select(refused => (refused.Kind, refused.Counterpart)));
            Assert.Equal(["information_sharing seat3 active", "non_aggression seat1 active"], talk.Lines()[^2..]);
        }
    }

    /// <summary>A new entry of a kind that is off is dropped as unavailable.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the twenty-second case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The refusal has the cause kind unavailable and a cap of 0, and nothing is stored.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ANewEntryOfAKindThatIsOffIsDroppedAsUnavailable()
    {
        var talk = new RecordingTalk();
        OfferedAgreement joint = RecordingTalk.Entry() with { Kind = AgreementKind.JointAction, Against = RecordingTalk.Human };

        AgreementRecordResult result = talk.Persist([joint], RecordingTalk.LimitsFor(AgreementOptionsText.UnlimitedOptions with { JointAction = AgreementAllowance.Off }));

        Assert.Equal([new NotRecordedAgreement(NotRecordedCause.KindUnavailable, AgreementKind.JointAction, RecordingTalk.Other, 0)], result.NotRecorded);
        Assert.Empty(talk.Lines());
    }

    /// <summary>Ending an agreement frees its slot for a new one in the same reply.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the twenty-third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No refusal, the old agreement is ended and the new one with another side is active.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void EndingAnAgreementFreesItsSlotForANewOneInTheSameReply()
    {
        var talk = new RecordingTalk();
        talk.Persist([RecordingTalk.Entry()]);
        int id = talk.Rows()[0].Id;

        AgreementRecordResult result = talk.Persist([RecordingTalk.Entry() with { With = RecordingTalk.Human }, RecordingTalk.Entry() with { Id = id, Status = AgreementStatus.Ended }], RecordingTalk.ExclusivePacts);

        Assert.Empty(result.NotRecorded);
        Assert.Equal(["non_aggression seat3 ended", "non_aggression seat1 active"], talk.Lines());
    }

    /// <summary>An entry that would be dropped anyway does not take the slot.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the twenty-fourth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: With either end of the draw, the valid entry is stored and the closed one dropped with no refusal.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AnEntryThatWouldBeDroppedAnywayDoesNotTakeTheSlot()
    {
        foreach (double draw in new[] { 0, 0.99 })
        {
            var talk = new RecordingTalk();

            AgreementRecordResult result = talk.Persist([RecordingTalk.Entry() with { With = RecordingTalk.Human, Status = AgreementStatus.Ended }, RecordingTalk.Entry()], RecordingTalk.ExclusivePacts, new CountingSources(draw));

            Assert.Equal([1, 1, 0], [result.StoredCount, result.DroppedCount, result.NotRecorded.Length]);
            Assert.Equal(["non_aggression seat3 active"], talk.Lines());
        }
    }

    /// <summary>Without limits there is no cap and no replacement.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the twenty-fifth case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both entries are stored and none is refused.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void WithoutLimitsThereIsNoCapAndNoReplacement()
    {
        var talk = new RecordingTalk();

        AgreementRecordResult result = talk.Persist([RecordingTalk.Entry() with { With = RecordingTalk.Human }, RecordingTalk.Entry()]);

        Assert.Equal([2, 0, 0], [result.StoredCount, result.DroppedCount, result.NotRecorded.Length]);
    }

    /// <summary>The limits draw exactly once from the unseeded stream, even when nothing is left out.</summary>
    /// <remarks>
    /// <para>Purpose: New: the reference draws once whenever limits are given.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One stream with the agreement-limits purpose and no seed, and one draw, for a reply with one entry and for an empty reply.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheLimitsDrawExactlyOnceFromTheUnseededStreamEvenWhenNothingIsLeftOut()
    {
        foreach (OfferedAgreement[] entries in new[] { new[] { RecordingTalk.Entry() }, [] })
        {
            var talk = new RecordingTalk();
            var sources = new CountingSources(0.5);

            talk.Persist(entries, RecordingTalk.LimitsFor(AgreementOptionsText.UnlimitedOptions), sources);

            Assert.Equal(1, sources.Draws);
            Assert.Equal([new RandomSequence(RandomPurpose.AgreementLimits, null)], sources.Opened);
        }
    }

    /// <summary>Without limits nothing is drawn.</summary>
    /// <remarks>
    /// <para>Purpose: New: a source that fails on any draw is not needed when no limits are given.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No stream is opened and nothing is drawn, even for several new entries.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void WithoutLimitsNothingIsDrawn()
    {
        var talk = new RecordingTalk();
        var sources = new CountingSources(0.5);

        talk.Persist([RecordingTalk.Entry(), RecordingTalk.Entry() with { With = RecordingTalk.Human }], null, sources);

        Assert.Equal(0, sources.Draws);
        Assert.Empty(sources.Opened);
    }

}
