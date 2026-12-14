using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Replies;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Tests what an orders reply decides about agreements.</summary>
/// <remarks>
/// <para>Purpose: Ports the parsing and applying cases of the reference, and covers how a consultation's marks reach the live state.</para>
/// <para>When to use: Run with the Replies tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AgreementDecisionTests
{
    /// <summary>The seat that decides.</summary>
    private static readonly SeatId Own = new(2);

    /// <summary>The seat of the agreements' other side.</summary>
    private static readonly SeatId Other = new(3);

    /// <summary>Builds a match on turn 5 with one human and three AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: Decisions need an agreement with another seat of the match.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: A fresh state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState Match() => DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai) with { TurnNumber = 5 };

    /// <summary>Stores one agreement and returns its number.</summary>
    /// <remarks>
    /// <para>Purpose: Each case starts from an agreement it can decide on.</para>
    /// <para>When to use: When a case builds its state.</para>
    /// <para>Expected outcome: The state and the number. The agreement is active and ends on turn 8 unless changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="change">Changes the row before it is stored, or null.</param>
    private static (MatchState State, int Id) Store(MatchState state, Func<SideAgreement, SideAgreement>? change = null)
    {
        var row = new SideAgreement(0, Own, Other, AgreementKind.NonAggression, 3, 8) { Terms = "No strikes.", Status = AgreementStatus.Active, Intent = AgreementIntent.Keep };
        (MatchDiplomacy diplomacy, SideAgreement stored) = AgreementRecords.Insert(state.Diplomacy, change is null ? row : change(row));
        return (state with { Diplomacy = diplomacy }, stored.Id);
    }

    /// <summary>Reads the field the way a reply carries it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: In the parsing cases.</para>
    /// <para>Expected outcome: The decisions and the reasons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="json">The field's value as JSON text.</param>
    private static (ImmutableArray<ParsedAgreementDecision> Decisions, ImmutableArray<string> Drops) Read(string json) => AgreementDecisionRows.Read(JsonNode.Parse(json), true);

    /// <summary>An omitted field gives nothing and a value that is not a list gives one reason.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No decisions, and one reason for the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOmittedFieldGivesNothingAndANonListGivesOneReason()
    {
        (ImmutableArray<ParsedAgreementDecision> none, ImmutableArray<string> noDrops) = AgreementDecisionRows.Read(null, false);

        Assert.Empty(none);
        Assert.Empty(noDrops);
        Assert.Equal(["agreementDecisions dropped: expected an array."], Read("\"keep\"").Drops);
    }

    /// <summary>A usable entry is kept with its reason cleaned.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: One decision with white space collapsed, and no reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUsableEntryIsKeptWithItsReasonCleaned()
    {
        (ImmutableArray<ParsedAgreementDecision> decisions, ImmutableArray<string> drops) = Read("[{\"id\":7,\"decision\":\"break\",\"reason\":\"  Their   front\\nis empty. \"}]");

        Assert.Equal([new ParsedAgreementDecision(7, AgreementDecision.Break, "Their front is empty.")], decisions);
        Assert.Empty(drops);
    }

    /// <summary>A bad number or decision is dropped with one reason.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No decisions and the same reason five times.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABadNumberOrDecisionIsDroppedWithTheSameReason()
    {
        const string Reason = "agreementDecisions entry dropped: expected a positive integer id and a decision of keep or break.";

        (ImmutableArray<ParsedAgreementDecision> decisions, ImmutableArray<string> drops) = Read("[{\"id\":0,\"decision\":\"keep\"},{\"id\":1e21,\"decision\":\"keep\"},{\"id\":\"7\",\"decision\":\"keep\"},{\"id\":7,\"decision\":\"betray\"},\"x\"]");

        Assert.Empty(decisions);
        Assert.Equal([Reason, Reason, Reason, Reason, Reason], drops);
    }

    /// <summary>A repeated number is dropped once and entries past the limit share one reason.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The first entry for a number stays. Fifteen entries stay of sixteen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARepeatedNumberIsDroppedOnceAndEntriesPastTheLimitShareOneReason()
    {
        (ImmutableArray<ParsedAgreementDecision> repeated, ImmutableArray<string> repeatedDrops) = Read("[{\"id\":3,\"decision\":\"keep\"},{\"id\":3,\"decision\":\"break\"}]");
        string many = "[" + string.Join(",", Enumerable.Range(1, AgreementLimits.MaxDecisions + 1).Select(id => $"{{\"id\":{id},\"decision\":\"keep\"}}")) + "]";
        (ImmutableArray<ParsedAgreementDecision> limited, ImmutableArray<string> limitedDrops) = Read(many);

        Assert.Single(repeated);
        Assert.Equal(["agreementDecisions entry dropped: agreement 3 appears more than once."], repeatedDrops);
        Assert.Equal(AgreementLimits.MaxDecisions, limited.Length);
        Assert.Equal([$"agreementDecisions dropped: at most {AgreementLimits.MaxDecisions} decisions are read."], limitedDrops);
    }

    /// <summary>A decision on an active agreement is stored with its reason and the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first apply case of the reference. The port keeps no event rows, so only the stored decision is checked.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The agreement holds break, the reason and turn 5, and nothing is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADecisionOnAnActiveAgreementIsStored()
    {
        (MatchState state, int id) = Store(Match());

        (MatchState result, ImmutableArray<string> drops) = AgreementDecisionApplication.Apply(state, Own, [new ParsedAgreementDecision(id, AgreementDecision.Break, "Open.")]);

        SideAgreement stored = AgreementRecords.Find(result.Diplomacy, id)!;
        Assert.Empty(drops);
        Assert.Equal(new object?[] { AgreementDecision.Break, "Open.", 5 }, new object?[] { stored.Decision, stored.DecisionReason, stored.DecisionTurn });
    }

    /// <summary>Another seat's, a proposed, an expired and an unknown agreement are each refused.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second apply case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Four reasons, the last naming agreement 999, and no stored decision.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherSeatsProposedExpiredAndUnknownAgreementsAreRefused()
    {
        (MatchState state, int theirs) = Store(Match(), row => row with { Seat = Other, Counterpart = Own });
        (state, int proposed) = Store(state, row => row with { Status = AgreementStatus.Proposed });
        (state, int expired) = Store(state, row => row with { EndTurn = 4 });

        (MatchState result, ImmutableArray<string> drops) = AgreementDecisionApplication.Apply(state, Own, [.. new[] { theirs, proposed, expired, 999 }.Select(id => new ParsedAgreementDecision(id, AgreementDecision.Keep, string.Empty))]);

        Assert.Equal(4, drops.Length);
        Assert.Contains("agreement 999 is not one of your active agreements", drops[3], StringComparison.Ordinal);
        Assert.All([theirs, proposed, expired], id => Assert.Null(AgreementRecords.Find(result.Diplomacy, id)!.Decision));
    }

    /// <summary>A decision is read from the envelope only when agreements are in play.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the gate of the reply parser.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: With the gate off the field is ignored and gives no reason, and with it on the decision is read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheReplyReaderReadsDecisionsOnlyWhenAgreementsAreInPlay()
    {
        var fixture = ReplyFixture.Create();
        const string Reply = "{\"strategy\":\"x\",\"agreementDecisions\":[{\"id\":2,\"decision\":\"keep\"}]}";

        ParsedReply off = ReplyReader.Read(Reply, fixture.Context())!;
        ParsedReply on = ReplyReader.Read(Reply, fixture.Context() with { AgreementDecisions = true })!;

        Assert.Empty(off.AgreementDecisions);
        Assert.Equal([new ParsedAgreementDecision(2, AgreementDecision.Keep, string.Empty)], on.AgreementDecisions);
    }

    /// <summary>A consultation carries over its own seen messages and decisions, and nothing it did not do.</summary>
    /// <remarks>
    /// <para>Purpose: The plan taken from a consultation's copy must not overwrite messages and agreements that changed in the live state meanwhile.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The shown message is seen, the new message stays new, the decision is stored on the agreement that is still active, and a decision on an agreement that was closed meanwhile is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatPlanningCarriesOnlyTheSeenMessagesAndTheDecisions()
    {
        GameMap map = StoredStates.Map("western_europe");
        (MatchState start, int kept) = Store(Match());
        (start, int closed) = Store(start);
        (MatchDiplomacy withMessages, SideMessage shown) = MessageRules.AddSent(start.Diplomacy, Other, Own, "Hello.", 4);
        start = start with { Diplomacy = withMessages };
        MatchState copy = start with { Diplomacy = MessageRules.MarkSeen(start.Diplomacy, [shown.Id]) };
        (copy, _) = AgreementDecisionApplication.Apply(copy, Own, [new ParsedAgreementDecision(kept, AgreementDecision.Break, "Open."), new ParsedAgreementDecision(closed, AgreementDecision.Keep, "Fine.")]);
        SeatPlanning plan = SeatPlanning.Of(start, copy, Own);
        (MatchDiplomacy later, SideMessage fresh) = MessageRules.AddSent(start.Diplomacy, Other, Own, "Later.", 5);
        MatchState live = start with { Diplomacy = later with { Agreements = [.. later.Agreements.Select(row => row.Id == closed ? row with { Status = AgreementStatus.Ended } : row)] } };

        MatchState put = plan.PutInto(map, live);

        Assert.Equal([shown.Id], plan.SeenMessages);
        Assert.True(put.Diplomacy.Messages.First(message => message.Id == shown.Id).IsSeen);
        Assert.False(put.Diplomacy.Messages.First(message => message.Id == fresh.Id).IsSeen);
        Assert.Equal(AgreementDecision.Break, AgreementRecords.Find(put.Diplomacy, kept)!.Decision);
        Assert.Null(AgreementRecords.Find(put.Diplomacy, closed)!.Decision);
    }
}
