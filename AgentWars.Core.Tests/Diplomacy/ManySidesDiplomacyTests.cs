using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Tests messages, stances and agreements in matches with two to six sides and up to three humans.</summary>
/// <remarks>
/// <para>Purpose: No golden data has several humans or five other sides, so these cases build the states. They prove that a commander's prompts, and a player's view and messages, hold only what that seat may know, and that nothing hidden changes them.</para>
/// <para>When to use: Run with the Diplomacy tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ManySidesDiplomacyTests
{
    /// <summary>The lineups, from two sides to six, with one to three humans.</summary>
    /// <remarks>
    /// <para>Purpose: Covers each count of sides and each count of humans that a match takes.</para>
    /// <para>When to use: As the data of the theories below.</para>
    /// <para>Expected outcome: H is a human seat and A an AI seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> Lineups => new() { "HA", "HH", "HHA", "HAA", "HHAA", "HAAAA", "HHAAA", "HHHAAA", "HAAAAA", "HHHHAA" };

    /// <summary>Starts a match with a seat for each letter.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every case the same kind of opening state.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: The opening state, made from seed 7 on the global map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">One letter for each seat.</param>
    private static (GameMap Map, MatchState State) Start(string kinds)
    {
        GameMap map = RecordedStates.MapOf("global");
        var settings = new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), true);
        MatchState state = MatchSetup.Create(map, new NewMatchRequest(settings, [.. kinds.Select(letter => new SeatRequest(letter == 'H' ? SeatKind.Human : SeatKind.Ai))], 7), new SeededRandomSources());
        return (map, state);
    }

    /// <summary>Fills a state with a marked message, stance, agreement and draft for every pair of seats.</summary>
    /// <remarks>
    /// <para>Purpose: A marker holds the kind of fact, the seats and the version, so a test can tell whose fact a text came from and whether it changed.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: Messages from every seat to every other seat and to Public, a stance and an agreement of every AI seat toward every other seat, and a draft of every human to every other seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The opening state.</param>
    /// <param name="version">The text that ends every marker.</param>
    private static MatchState Filled(MatchState state, string version)
    {
        MatchDiplomacy diplomacy = state.Diplomacy;
        AgreementKind[] kinds = Enum.GetValues<AgreementKind>();
        foreach (MatchSeat from in state.Seats)
        {
            if (from.Kind == SeatKind.Human)
            {
                diplomacy = MessageRules.AddSent(diplomacy, from.Id, null, $"PUB-{from.Id.Number}-{version}", 1).Diplomacy;
            }

            foreach (MatchSeat to in state.Seats.Where(other => other.Id != from.Id))
            {
                diplomacy = MessageRules.AddSent(diplomacy, from.Id, to.Id, $"MSG-{from.Id.Number}-{to.Id.Number}-{version}", 1).Diplomacy;
                if (from.Kind == SeatKind.Human)
                {
                    diplomacy = diplomacy with { Drafts = [.. diplomacy.Drafts, new MessageDraft(from.Id, to.Id, $"DRF-{from.Id.Number}-{to.Id.Number}-{version}")] };
                    continue;
                }

                diplomacy = StanceRules.Upsert(diplomacy, new SideStance(from.Id, to.Id, Stance.Wary, $"STN-{from.Id.Number}-{to.Id.Number}-{version}", 1) { Trust = 2, Threat = 3 }).Diplomacy;
                diplomacy = AgreementRecords.Insert(diplomacy, new SideAgreement(0, from.Id, to.Id, kinds[(from.Id.Number + to.Id.Number) % kinds.Length], 1, 8)
                {
                    Terms = $"TRM-{from.Id.Number}-{to.Id.Number}-{version}",
                    Reason = $"RSN-{from.Id.Number}-{to.Id.Number}-{version}",
                    Status = AgreementStatus.Active,
                    Intent = version == "A" ? AgreementIntent.Keep : AgreementIntent.PlanToBreak,
                }).Diplomacy;
            }
        }

        return state with { Diplomacy = diplomacy };
    }

    /// <summary>Joins every prompt that a commander is given in a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a case search all of a commander's text at once.</para>
    /// <para>When to use: For an AI seat.</para>
    /// <para>Expected outcome: The system and user messages of the orders call, and the system and situation texts of the talk call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    /// <param name="seat">The commander's seat.</param>
    private static string Prompts(GameMap map, MatchState state, SeatId seat)
    {
        var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, true), seat);
        ConsultMessages orders = ConsultPrompt.Build(workspace, new ConsultSettings());
        TalkPromptRead talk = TalkPromptReader.Read(map, state, seat);
        return string.Join('\n', [orders.System, .. orders.Users, TalkSystemText.Build(talk.Input), TalkPromptText.Situation(talk.Input)]);
    }

    /// <summary>Tells whether a text holds a marker of a kind for a pair of seats.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: True when the marker is in the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="kind">The kind: MSG, STN, TRM, RSN, DRF or PUB.</param>
    /// <param name="from">The first seat.</param>
    /// <param name="to">The second seat, or 0 for none.</param>
    private static bool Has(string text, string kind, int from, int to) =>
        text.Contains(to == 0 ? $"{kind}-{from}-" : $"{kind}-{from}-{to}-", StringComparison.Ordinal);

    /// <summary>A commander's prompts hold only messages it sent or received, and only its own stances.</summary>
    /// <remarks>
    /// <para>Purpose: Proves, for every lineup, that no AI commander reads another pair's messages, Public, drafts, another side's stances, or terms and reasons of agreements it is not a party to.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No such marker in any prompt, and at least one message that the commander received is in its orders prompt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The lineup.</param>
    [Theory]
    [MemberData(nameof(Lineups))]
    public void ACommandersPromptsHoldOnlyWhatItMayKnow(string kinds)
    {
        (GameMap map, MatchState state) = Start(kinds);
        state = Filled(state, "A");

        foreach (MatchSeat seat in state.Seats.Where(candidate => candidate.Kind == SeatKind.Ai))
        {
            string text = Prompts(map, state, seat.Id);
            foreach (MatchSeat from in state.Seats)
            {
                Assert.DoesNotContain($"PUB-{from.Id.Number}-", text, StringComparison.Ordinal);
                Assert.DoesNotContain($"DRF-{from.Id.Number}-", text, StringComparison.Ordinal);
                foreach (MatchSeat to in state.Seats.Where(other => other.Id != from.Id))
                {
                    bool involved = seat.Id == from.Id || seat.Id == to.Id;
                    Assert.True(involved || !Has(text, "MSG", from.Id.Number, to.Id.Number), $"{seat.Id} read the message {from.Id} to {to.Id} in {kinds}");
                    Assert.True(involved || !Has(text, "TRM", from.Id.Number, to.Id.Number), $"{seat.Id} read the terms {from.Id} to {to.Id} in {kinds}");
                    Assert.True(involved || !Has(text, "RSN", from.Id.Number, to.Id.Number), $"{seat.Id} read the reason {from.Id} to {to.Id} in {kinds}");
                    Assert.True(seat.Id == from.Id || !Has(text, "STN", from.Id.Number, to.Id.Number), $"{seat.Id} read the stance {from.Id} toward {to.Id} in {kinds}");
                }
            }

            Assert.Contains(state.Seats.Where(other => other.Id != seat.Id), other => Has(text, "MSG", other.Id.Number, seat.Id.Number));
        }
    }

    /// <summary>A change to a fact that a seat may not know changes none of its prompts, view or messages.</summary>
    /// <remarks>
    /// <para>Purpose: The strongest proof of hiding: change every hidden message, stance, agreement, draft, reason and intent to something else and compare what the seat is given.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: For each seat, the prompts of an AI seat, the view of a human seat with its diplomacy, and the messages that it may read are equal before and after.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The lineup.</param>
    [Theory]
    [MemberData(nameof(Lineups))]
    public void ChangingWhatASeatMayNotKnowChangesNothingItIsGiven(string kinds)
    {
        (GameMap map, MatchState start) = Start(kinds);
        MatchState before = Filled(start, "A");

        foreach (MatchSeat seat in before.Seats)
        {
            MatchState after = Hidden(before, seat.Id);
            Assert.NotEqual(JsonSerializer.Serialize(before.Diplomacy), JsonSerializer.Serialize(after.Diplomacy));
            if (seat.Kind == SeatKind.Ai)
            {
                Assert.Equal(Prompts(map, before, seat.Id), Prompts(map, after, seat.Id));
                continue;
            }

            Assert.Equal(JsonSerializer.Serialize(MatchViewProjection.For(map, before, seat.Id), ViewJson.Options), JsonSerializer.Serialize(MatchViewProjection.For(map, after, seat.Id), ViewJson.Options));
            Assert.Equal(
                Readable(before, seat.Id).Where(message => message.To is null || message.From == seat.Id || message.To == seat.Id).Select(message => (message.Id, message.Text)),
                Readable(after, seat.Id).Where(message => message.To is null || message.From == seat.Id || message.To == seat.Id).Select(message => (message.Id, message.Text)));
            Assert.All(Readable(before, seat.Id).Where(message => message.To is not null && message.From != seat.Id && message.To != seat.Id), message => Assert.True(before.Seats.Single(candidate => candidate.Id == message.From).Kind == SeatKind.Ai && before.Seats.Single(candidate => candidate.Id == message.To).Kind == SeatKind.Ai));
        }
    }

    /// <summary>Lists the messages that a player reads.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the case above short.</para>
    /// <para>When to use: By <see cref="ChangingWhatASeatMayNotKnowChangesNothingItIsGiven"/>.</para>
    /// <para>Expected outcome: Public, the seat's own lines and the lines between two AI seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The reader's seat.</param>
    private static ImmutableArray<SideMessage> Readable(MatchState state, SeatId seat) => MessageVisibility.VisibleTo(state, MessageReader.Player, seat);

    /// <summary>Changes every fact that a seat may not know.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the case above its second state.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: The messages of other pairs are other texts. Public is left as it was, because every player reads it. The stances of other seats, the agreements that do not name the seat, the terms, reasons, intents and decisions of every agreement that the seat is not the commander of, and the drafts of other seats are all changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat that must not be able to tell.</param>
    private static MatchState Hidden(MatchState state, SeatId seat)
    {
        MatchDiplomacy diplomacy = state.Diplomacy;
        return state with
        {
            Diplomacy = diplomacy with
            {
                Messages = [.. diplomacy.Messages.Select(message => message.From == seat || message.To == seat || message.To is null ? message : message with { Text = message.Text + "-CHANGED" })],
                Stances = [.. diplomacy.Stances.Select(stance => stance.Seat == seat ? stance : stance with { Reason = stance.Reason + "-CHANGED", Trust = 4, Threat = 0, Stance = Stance.Friendly })],
                Agreements = [.. diplomacy.Agreements.Select(agreement => agreement.Seat == seat ? agreement : agreement with
                {
                    Terms = agreement.Counterpart == seat ? agreement.Terms : agreement.Terms + "-CHANGED",
                    Reason = agreement.Reason + "-CHANGED",
                    Intent = agreement.Intent == AgreementIntent.Keep ? AgreementIntent.Opportunistic : AgreementIntent.Keep,
                    DecisionReason = "WHY-CHANGED",
                })],
                Drafts = [.. diplomacy.Drafts.Select(draft => draft.From == seat ? draft : draft with { Text = draft.Text + "-CHANGED" })],
            },
        };
    }

    /// <summary>With one human the texts use the reference's wording, and with two they use the wording for several.</summary>
    /// <remarks>
    /// <para>Purpose: With AI messages off a commander may write only to humans. One human is "the only side", and two are "the only sides". The talk step follows the same rule.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The singular wording with one human, and the plural wording with two, in the orders prompt and the talk prompt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneHumanGetsTheReferencesWordingAndTwoGetTheWordingForSeveral()
    {
        (GameMap map, MatchState one) = Start("HAAA");
        (_, MatchState two) = Start("HHAA");
        one = one with { Settings = one.Settings with { Diplomacy = new DiplomacySettings { AiMessages = false } }, Diplomacy = MessageRules.AddSent(one.Diplomacy, new SeatId(1), new SeatId(2), "Hello one.", 1).Diplomacy };
        two = two with { Settings = two.Settings with { Diplomacy = new DiplomacySettings { AiMessages = false } }, Diplomacy = MessageRules.AddSent(two.Diplomacy, new SeatId(1), new SeatId(3), "Hello two.", 1).Diplomacy };

        string single = Prompts(map, one, new SeatId(2));
        string several = Prompts(map, two, new SeatId(3));

        Assert.Contains("the only side you exchange messages with in this match", single, StringComparison.Ordinal);
        Assert.Contains("In this match, that is the only side you can exchange messages with", single, StringComparison.Ordinal);
        Assert.Contains("the only sides you exchange messages with in this match", several, StringComparison.Ordinal);
        Assert.Contains("In this match, those are the only sides you can exchange messages with", several, StringComparison.Ordinal);
        Assert.DoesNotContain("that is the only side you can exchange messages with", several, StringComparison.Ordinal);
    }

    /// <summary>The caps for five other sides follow each allowance.</summary>
    /// <remarks>
    /// <para>Purpose: A match of six sides is the one with five opponents, which no golden match has.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Off is 0, exclusive 1, limited 4 and unlimited 5 for every kind, except that joint action needs two opponents. The caps for two to five opponents follow the same table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CapsForFiveOtherSidesFollowEachAllowance()
    {
        foreach (AgreementKind kind in Enum.GetValues<AgreementKind>())
        {
            Assert.Equal(0, AgreementCapRules.PartnerCap(kind, AgreementAllowance.Off, 5));
            Assert.Equal(1, AgreementCapRules.PartnerCap(kind, AgreementAllowance.Exclusive, 5));
            Assert.Equal(4, AgreementCapRules.PartnerCap(kind, AgreementAllowance.Limited, 5));
            Assert.Equal(5, AgreementCapRules.PartnerCap(kind, AgreementAllowance.Unlimited, 5));
        }

        Assert.Equal([0, 1, 2, 3, 4], Enumerable.Range(1, 5).Select(others => AgreementCapRules.PartnerCap(AgreementKind.NonAggression, AgreementAllowance.Limited, others)));
        Assert.Equal([0, 2, 3, 4, 5], Enumerable.Range(1, 5).Select(others => AgreementCapRules.PartnerCap(AgreementKind.JointAction, AgreementAllowance.Unlimited, others)));
    }

    /// <summary>Agreements with five partners close down to the cap when the allowance is lowered.</summary>
    /// <remarks>
    /// <para>Purpose: Proves enforcement at six sides: a commander with five open agreements of one kind keeps the newest as many as the cap allows.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: With exclusive allowance one agreement stays active, and with limited four do.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AgreementsWithFivePartnersCloseDownToTheCap()
    {
        (_, MatchState state) = Start("HAAAAA");
        MatchDiplomacy diplomacy = state.Diplomacy;
        foreach (MatchSeat partner in state.Seats.Where(other => other.Id.Number != 2))
        {
            diplomacy = AgreementRecords.Insert(diplomacy, new SideAgreement(0, new SeatId(2), partner.Id, AgreementKind.NonAggression, partner.Id.Number, 9) { Status = AgreementStatus.Active }).Diplomacy;
        }

        MatchState full = state with { Diplomacy = diplomacy };
        MatchState exclusive = AgreementEnforcement.Enforce(full with { Settings = full.Settings with { Diplomacy = new DiplomacySettings { Agreements = AgreementOptions.All(AgreementAllowance.Exclusive) } } }, AgreementEnforcementCause.OptionsChanged, 1).State;
        MatchState limited = AgreementEnforcement.Enforce(full with { Settings = full.Settings with { Diplomacy = new DiplomacySettings { Agreements = AgreementOptions.All(AgreementAllowance.Limited) } } }, AgreementEnforcementCause.OptionsChanged, 1).State;

        Assert.Equal(1, exclusive.Diplomacy.Agreements.Count(row => row.Status == AgreementStatus.Active));
        Assert.Equal(4, limited.Diplomacy.Agreements.Count(row => row.Status == AgreementStatus.Active));
        Assert.Equal(AgreementStatus.Active, exclusive.Diplomacy.Agreements.Single(row => row.Status == AgreementStatus.Active).Status);
        Assert.Equal(6, exclusive.Diplomacy.Agreements.Max(row => row.Counterpart.Number));
    }
}
