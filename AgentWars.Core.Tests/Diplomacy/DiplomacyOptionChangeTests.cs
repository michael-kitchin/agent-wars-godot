using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks the change of the message and agreement options during a match.</summary>
/// <remarks>
/// <para>Purpose: Checks the change of the message and agreement options during a match.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The message and agreement cases of <c>matchOptionsWrite.test.ts</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DiplomacyOptionChangeTests
{
    /// <summary>The human seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Human = new(1);

    /// <summary>The first commander seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Own = new(2);

    /// <summary>The second commander seat of the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Names a seat once.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Other = new(3);

    /// <summary>Builds a match of one human and two AI seats on turn 3.</summary>
    /// <remarks>
    /// <para>Purpose: The cases change options during a match.</para>
    /// <para>When to use: In every test of this file.</para>
    /// <para>Expected outcome: A match with default options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Three() => DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai) with { TurnNumber = 3 };

    /// <summary>Builds the choice that keeps the stored options.</summary>
    /// <remarks>
    /// <para>Purpose: Each case changes one part.</para>
    /// <para>When to use: In every test of this file.</para>
    /// <para>Expected outcome: The current choice of the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    private static DiplomacyChoice Same(MatchState state) => new(state.Settings.Diplomacy.AiMessages, state.Settings.Diplomacy.Agreements);

    /// <summary>A changed agreement choice is stored with the other options.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>a changed agreement choice is stored with the other options</c> of <c>matchOptionsWrite.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The agreements read back as chosen, and the other fixed options are as before.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AChangedAgreementChoiceIsStoredWithTheOtherOptions()
    {
        MatchState state = DiplomacyMatches.With(Three(), new DiplomacySettings { KnockedOutMayMessage = true, RevealDirectMessages = true });
        AgreementOptions changed = AgreementOptions.Default with { JointAction = AgreementAllowance.Off };

        MatchState after = DiplomacyOptionChange.Apply(state, Same(state) with { Agreements = changed });

        Assert.Equal(changed, after.Settings.Diplomacy.Agreements);
        Assert.Equal([true, true, true], [after.Settings.Diplomacy.KnockedOutMayMessage, after.Settings.Diplomacy.RevealDirectMessages, after.Settings.Diplomacy.AiMessages]);
    }

    /// <summary>Only a changed agreement choice clears the notes of what the limits left out.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of that name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A write that keeps the allowances keeps the note, and one that changes them clears every note.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OnlyAChangedAgreementChoiceClearsTheNotesOfWhatTheLimitsLeftOut()
    {
        MatchState state = Three();
        var note = new AgreementLimitNote(Own, 1, [new NotRecordedAgreement(NotRecordedCause.OverLimit, AgreementKind.NonAggression, Human, 0)]);
        state = state with { Diplomacy = AgreementLimitNotes.Write(state.Diplomacy, Own, note) };

        MatchState same = DiplomacyOptionChange.Apply(state, Same(state) with { AiMessages = false });
        Assert.Equal(note, AgreementLimitNotes.Of(same.Diplomacy, Own));

        MatchState changed = DiplomacyOptionChange.Apply(state, Same(state) with { Agreements = AgreementOptions.Default with { JointAction = AgreementAllowance.Off } });
        Assert.Null(AgreementLimitNotes.Of(changed.Diplomacy, Own));
    }

    /// <summary>Turning AI messages off stores it and keeps the player's drafts.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of that name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The option is off and the draft is still there.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TurningAiMessagesOffStoresItAndKeepsThePlayersDrafts()
    {
        MatchState state = Three();
        state = state with { Diplomacy = MessageRules.Stage(state.Diplomacy, Human, Own, "a draft") };

        MatchState after = DiplomacyOptionChange.Apply(state, Same(state) with { AiMessages = false });

        Assert.False(after.Settings.Diplomacy.AiMessages);
        Assert.Single(after.Diplomacy.Drafts);
    }

    /// <summary>Turning AI messages back on marks unread AI-to-AI messages seen and leaves the player's messages unread.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of that name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The message between commanders is seen, the one from the player is not.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TurningAiMessagesBackOnMarksAiToAiMessagesSeenAndLeavesThePlayersUnread()
    {
        MatchState state = Three();
        MatchDiplomacy talk = MessageRules.AddSent(state.Diplomacy, Human, Own, "from the player", 1).Diplomacy;
        talk = MessageRules.AddSent(talk, Other, Own, "between commanders", 1).Diplomacy;
        state = DiplomacyOptionChange.Apply(state with { Diplomacy = talk }, Same(state) with { AiMessages = false });
        Assert.Equal(2, state.Diplomacy.Messages.Count(message => !message.IsSeen));

        state = DiplomacyOptionChange.Apply(state, Same(state) with { AiMessages = true });

        Assert.True(state.Settings.Diplomacy.AiMessages);
        Assert.Equal(["from the player"], state.Diplomacy.Messages.Where(message => !message.IsSeen).Select(message => message.Text));
    }

    /// <summary>A write that leaves AI messages on keeps unread messages unread.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of that name.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unread message stays unread.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AWriteThatLeavesAiMessagesOnKeepsUnreadMessagesUnread()
    {
        MatchState state = Three();
        state = state with { Diplomacy = MessageRules.AddSent(state.Diplomacy, Human, Own, "delivered", 1).Diplomacy };

        MatchState after = DiplomacyOptionChange.Apply(state, Same(state));

        Assert.Single(after.Diplomacy.Messages.Where(message => !message.IsSeen));
    }

    /// <summary>A choice that changes nothing changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: New: the host calls this for every settings request, so an unchanged one must leave the match as it was.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The settings, messages, drafts, stances, agreements and notes are equal.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AChoiceThatChangesNothingChangesNothing()
    {
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai) with { TurnNumber = 3, Diplomacy = StoredStates.Talk() };

        MatchState after = DiplomacyOptionChange.Apply(state, Same(state));

        Assert.Equal(state.Settings, after.Settings);
        Assert.Equal(state.Diplomacy.Messages, after.Diplomacy.Messages);
        Assert.Equal(state.Diplomacy.Drafts, after.Diplomacy.Drafts);
        Assert.Equal(state.Diplomacy.Stances, after.Diplomacy.Stances);
        Assert.Equal(state.Diplomacy.Agreements.Select(row => row.Status), after.Diplomacy.Agreements.Select(row => row.Status));
        Assert.Equal(state.Diplomacy.LimitNotes.Length, after.Diplomacy.LimitNotes.Length);
    }

    /// <summary>A new choice ends the agreements it no longer allows.</summary>
    /// <remarks>
    /// <para>Purpose: New: the change enforces the limits as the reference's handler does after the write.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The older agreement with a partner ends when non-aggression becomes exclusive.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ANewChoiceEndsTheAgreementsItNoLongerAllows()
    {
        MatchState state = Three();
        (MatchDiplomacy diplomacy, SideAgreement first) = AgreementRecords.Insert(state.Diplomacy, new SideAgreement(0, Own, Human, AgreementKind.NonAggression, 1, 9) { Terms = "x", Status = AgreementStatus.Active, Intent = AgreementIntent.Keep });
        (diplomacy, SideAgreement second) = AgreementRecords.Insert(diplomacy, new SideAgreement(0, Own, Other, AgreementKind.NonAggression, 2, 9) { Terms = "y", Status = AgreementStatus.Active, Intent = AgreementIntent.Keep });
        state = state with { Diplomacy = diplomacy };

        MatchState after = DiplomacyOptionChange.Apply(state, Same(state) with { Agreements = AgreementOptions.All(AgreementAllowance.Exclusive) });

        Assert.Equal([AgreementStatus.Ended, AgreementStatus.Active], [AgreementRecords.Find(after.Diplomacy, first.Id)!.Status, AgreementRecords.Find(after.Diplomacy, second.Id)!.Status]);
    }

}
