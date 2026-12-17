using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Tests the two texts of a talk prompt and the reader that fills them.</summary>
/// <remarks>
/// <para>Purpose: Ports the turn-form cases of the reference's tests of the talk prompt, its input, its standings and its system text. The cases about a battle are held by <c>BattleTalkTests</c> and <c>ExportedBattleTalkPromptTests</c>.</para>
/// <para>When to use: Run with the Talk tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TalkPromptTests
{
    /// <summary>All five kinds of agreement.</summary>
    private static readonly ImmutableArray<AgreementKind> AllKinds = [AgreementKind.NonAggression, AgreementKind.CeasefireInPlace, AgreementKind.NoEntryZone, AgreementKind.JointAction, AgreementKind.InformationSharing];

    /// <summary>Builds an input with two other sides.</summary>
    /// <remarks>
    /// <para>Purpose: Every case changes only the field it is about.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: An input with all five kinds, no standings, no limits and no broadcasts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static TalkPromptInput Input() => new()
    {
        OwnSideLabel = "Southern France",
        TurnNumber = 4,
        Sides =
        [
            new TalkSide { Code = "a1", Label = "Southern France", IsOwn = true },
            new TalkSide { Code = "a2", Label = "Northern France", IsOwn = false, Stance = Stance.Wary, StanceReason = "They broke a deal.", Trust = 1 },
            new TalkSide { Code = "a3", Label = "Iberia", IsOwn = false, OutTurn = 3 },
        ],
        LastStrategy = "Hold the river.",
        RecentTurnsSection = string.Empty,
        Threads =
        [
            new TalkThread("a2", [new TalkLine(3, true, "Peace?", false, 1), new TalkLine(3, false, "Say \"no\" to him.", true, 2)]),
            new TalkThread("a3", []),
        ],
        Agreements = null,
        AgreementKinds = AllKinds,
        MessagePartners = [],
        AgreementLimitsText = null,
        StandingsText = null,
        HoldFireText = null,
        Broadcasts = null,
    };

    /// <summary>The system text names the side, the limit, the trust rules and the stance basis.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The side, the 280 character limit, the scale from 0 to 4 and the loss lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSystemTextNamesTheSideTheLimitAndTheStanceBasis()
    {
        string text = TalkSystemText.Build(Input());

        Assert.StartsWith("You are the commander of Southern France in a turn-based war game. This step is for diplomacy only.", text, StringComparison.Ordinal);
        Assert.Contains("at most 280 characters", text, StringComparison.Ordinal);
        Assert.Contains("trust, from 0 to 4", text, StringComparison.Ordinal);
        Assert.Contains("as the loss lines in Recent Turn Notes and the Record column show", text, StringComparison.Ordinal);
        Assert.Contains("hostile, wary, neutral, cordial, friendly", text, StringComparison.Ordinal);
    }

    /// <summary>The situation nests its headings, marks one new line and quotes safely.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Messages is a second level heading, each thread a third level one, the new line is marked and a double quote becomes a single quote.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSituationNestsMarksOneNewLineAndQuotesSafely()
    {
        string text = TalkPromptText.Situation(Input());

        Assert.Contains("## Messages\n\n### With Northern France (a2)\n- Turn 3, you said: \"Peace?\"\n- Turn 3, they said: \"Say 'no' to him.\" (new)", text, StringComparison.Ordinal);
        Assert.Contains("### With Iberia (a3) (out of the match)\n- No messages yet.", text, StringComparison.Ordinal);
        Assert.Equal(1, text.Split("(new)").Length - 1);
    }

    /// <summary>The Sides table has a Record column only when a side has a record.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case of the reference, and the one about scores that were not reported.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Without records four columns. With a record five, and a missing score reads "not reported".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSidesTableHasARecordColumnOnlyWhenASideHasARecord()
    {
        TalkPromptInput plain = Input();
        TalkPromptInput recorded = plain with { Sides = [.. plain.Sides.Select(side => side.Code == "a2" ? side with { Record = "Record, turns 1 to 3: no losses either way." } : side)] };

        string without = TalkPromptText.Situation(plain);
        string with = TalkPromptText.Situation(recorded);

        Assert.Contains("| Side | Code | Status | Your stance |\n| --- | --- | --- | --- |", without, StringComparison.Ordinal);
        Assert.Contains("| Side | Code | Status | Your stance | Record |", with, StringComparison.Ordinal);
        Assert.Contains("| Northern France | a2 | Active | wary (trust 1, threat not reported): They broke a deal. | Record, turns 1 to 3: no losses either way. |", with, StringComparison.Ordinal);
        Assert.Contains("| Southern France (you) | a1 | Active | - | - |", with, StringComparison.Ordinal);
        Assert.Contains("| Iberia | a3 | Out since turn 3 | not set | - |", with, StringComparison.Ordinal);
    }

    /// <summary>Your agreements follows the Sides table only when the ledger is shown, and the limits sit inside it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases about the agreements section and its limits text.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: No section for a null ledger. With one, the limits text follows the lines after a blank line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void YourAgreementsShowsOnlyWithALedgerAndHoldsTheLimits()
    {
        TalkPromptInput shown = Input() with { Agreements = [], AgreementLimitsText = "### Agreement limits\nYou have 2 other sides." };

        string hidden = TalkPromptText.Situation(Input());
        string text = TalkPromptText.Situation(shown);

        Assert.DoesNotContain("## Your agreements", hidden, StringComparison.Ordinal);
        Assert.Contains("## Your agreements\n", text, StringComparison.Ordinal);
        Assert.Contains("\n\n### Agreement limits\nYou have 2 other sides.\n\n## Your last plan", text, StringComparison.Ordinal);
        Assert.True(text.IndexOf("## Sides", StringComparison.Ordinal) < text.IndexOf("## Your agreements", StringComparison.Ordinal));
    }

    /// <summary>The standings and the held fire have their sections only when they have text, in their places.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases about the standings and held fire sections, and the standings bullet of the system text.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Standings sit between the sides and the agreements, held fire sits directly before the last plan, and without text the situation has neither.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStandingsAndTheHeldFireSitInTheirPlacesOnlyWithText()
    {
        TalkPromptInput full = Input() with { Agreements = [], StandingsText = "| Place |", HoldFireText = "Holding automatic fire: ..." };

        string text = TalkPromptText.Situation(full);
        string plain = TalkPromptText.Situation(Input());

        Assert.True(text.IndexOf("## Sides", StringComparison.Ordinal) < text.IndexOf("## Standings\n| Place |", StringComparison.Ordinal));
        Assert.True(text.IndexOf("## Standings", StringComparison.Ordinal) < text.IndexOf("## Your agreements", StringComparison.Ordinal));
        Assert.Contains("## Holding automatic fire\nHolding automatic fire: ...\n\n## Your last plan", text, StringComparison.Ordinal);
        Assert.DoesNotContain("## Standings", plain, StringComparison.Ordinal);
        Assert.DoesNotContain("## Holding automatic fire", plain, StringComparison.Ordinal);
        Assert.DoesNotContain("The Standings section ranks", TalkSystemText.Build(Input()), StringComparison.Ordinal);
        Assert.Contains("The Standings section ranks", TalkSystemText.Build(full), StringComparison.Ordinal);
    }

    /// <summary>Broadcasts sit directly before Messages, and a situation without them has no heading.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two cases about the broadcasts and the last plan.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The section is placed before Messages, and a missing last plan reads "(none yet)".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BroadcastsSitDirectlyBeforeMessages()
    {
        TalkPromptInput with = Input() with { Broadcasts = "## Broadcasts\nEach commander writes propaganda.", LastStrategy = null };

        string text = TalkPromptText.Situation(with);

        Assert.Contains("## Your last plan\n(none yet)", text, StringComparison.Ordinal);
        Assert.Contains("## Broadcasts\nEach commander writes propaganda.\n\n## Messages", text, StringComparison.Ordinal);
        Assert.DoesNotContain("## Broadcasts", TalkPromptText.Situation(Input()), StringComparison.Ordinal);
    }

    /// <summary>The system text explains agreements for the kinds offered and says nothing about them with none.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases about the agreements block, the kinds in use, the limits bullets and the match with no kind.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The block and the reply shape appear for kinds, the hold fire bullet closes the block, and with no kind there is only the hold fire block and a plain reply rule.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSystemTextExplainsAgreementsOnlyForTheKindsOffered()
    {
        string all = TalkSystemText.Build(Input());
        string some = TalkSystemText.Build(Input() with { AgreementKinds = [AgreementKind.NonAggression, AgreementKind.InformationSharing] });
        string none = TalkSystemText.Build(Input() with { AgreementKinds = [] });
        string limited = TalkSystemText.Build(Input() with { AgreementLimitsText = "limits" });

        Assert.Contains("that step will show you the same messages and your agreements.", all, StringComparison.Ordinal);
        Assert.Contains("\nAgreements:\n- ", all, StringComparison.Ordinal);
        Assert.Contains("\"agreements\":[", all, StringComparison.Ordinal);
        Assert.DoesNotContain("no_entry_zone", some, StringComparison.Ordinal);
        Assert.Contains("non_aggression", some, StringComparison.Ordinal);
        Assert.DoesNotContain("\nAgreements:\n", none, StringComparison.Ordinal);
        Assert.DoesNotContain("\"agreements\":[", none, StringComparison.Ordinal);
        Assert.Contains("\nHolding automatic fire:\n- ", none, StringComparison.Ordinal);
        Assert.EndsWith("Use the side codes from the Sides table. Either list may be empty.", none, StringComparison.Ordinal);
        Assert.Contains("that step will show you the same messages.", none, StringComparison.Ordinal);
        Assert.NotEqual(all, limited);
    }

    /// <summary>The unavailable deals bullet appears only when a kind is left out.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case about the bullet that ends the list of what the seat may do.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The bullet is missing with all kinds and present with some left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheUnavailableDealsBulletAppearsOnlyWhenAKindIsLeftOut()
    {
        string all = TalkSystemText.Build(Input());
        string some = TalkSystemText.Build(Input() with { AgreementKinds = [AgreementKind.NonAggression] });

        Assert.Null(DiplomacyRuleText());
        Assert.NotEqual(all.Length, some.Length);
        Assert.Contains(AgentWars.Core.Prompts.DiplomacyRuleText.UnavailableDealsBullet([AgreementKind.NonAggression]) ?? "-", some, StringComparison.Ordinal);
    }

    /// <summary>The bullet that unavailable deals reads for all kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the case above its expected null.</para>
    /// <para>When to use: By that case.</para>
    /// <para>Expected outcome: Null, because every kind is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string? DiplomacyRuleText() => AgentWars.Core.Prompts.DiplomacyRuleText.UnavailableDealsBullet(AllKinds);

    /// <summary>A match with no kind that stops fighting asks for no promise to hold fire.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the last case of the reference.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The hold fire bullet of a match with only the zone and information kinds differs from the bullet of a match with a pact kind.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoPactKindAsksForNoPromiseToHoldFire()
    {
        string pact = TalkSystemText.Build(Input() with { AgreementKinds = [AgreementKind.NonAggression] });
        string noPact = TalkSystemText.Build(Input() with { AgreementKinds = [AgreementKind.NoEntryZone, AgreementKind.InformationSharing] });

        Assert.Contains(AgentWars.Core.Prompts.HoldAutomaticFireAgainstRuleText.TalkBullet(true), pact, StringComparison.Ordinal);
        Assert.Contains(AgentWars.Core.Prompts.HoldAutomaticFireAgainstRuleText.TalkBullet(false), noPact, StringComparison.Ordinal);
    }

    /// <summary>The system text names the one partner, and keeps the bullet for every side without one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports both cases of the reference's test of the system text, and adds one for several partners, which the reference cannot have.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: With one partner, one message to that side and the words that it is the only side. With two, both are named as the only sides. Without, one message to each other side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSystemTextNamesThePartners()
    {
        string with = TalkSystemText.Build(Input() with { MessagePartners = [new TalkPartner("Iberia", "a3")] });
        string several = TalkSystemText.Build(Input() with { MessagePartners = [new TalkPartner("Northern France", "h1"), new TalkPartner("Iberia", "h2")] });
        string without = TalkSystemText.Build(Input());

        Assert.Contains("- Send one short message to Iberia (a3). In this match, that is the only side you can exchange messages with.", with, StringComparison.Ordinal);
        Assert.DoesNotContain("each other side. A message", with, StringComparison.Ordinal);
        Assert.Contains("- Send one short message to each of these sides: Northern France (h1), Iberia (h2). In this match, those are the only sides you can exchange messages with. A message is one or two sentences, at most 280 characters.", several, StringComparison.Ordinal);
        Assert.DoesNotContain("each other side. A message", several, StringComparison.Ordinal);
        Assert.Contains("- Send one short message to each other side. A message is one or two sentences", without, StringComparison.Ordinal);
    }

    /// <summary>With AI messages off a commander may write only to the human, and sees only that thread.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first, second, third and fifth cases of the reference's test of the input.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The one human is the only side to write to and the partner. The stance toward another AI is not shown and its record is. With AI messages on there is no partner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithAiMessagesOffACommanderMayAddressOnlyTheHuman()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { AiMessages = false });
        SeatId human = state.Seats[0].Id;
        SeatId own = state.Seats[1].Id;
        SeatId other = state.Seats[2].Id;
        MatchState on = DiplomacyMatches.With(state, new DiplomacySettings { AiMessages = true });
        MatchDiplomacy talk = MessageRules.AddSent(state.Diplomacy, human, own, "From the human.", 1).Diplomacy;
        talk = MessageRules.AddSent(talk, other, own, "From another AI.", 1).Diplomacy;
        state = state with { Diplomacy = talk };
        on = on with { Diplomacy = talk };

        TalkPromptRead read = TalkPromptReader.Read(map, state, own);
        TalkPromptRead all = TalkPromptReader.Read(map, on, own);

        Assert.Equal([human], read.Addressable);
        Assert.Equal([state.Seats[0].Code.ToString()], read.SideCodes);
        Assert.Equal([new TalkPartner(state.Seats[0].Home.DisplayName, state.Seats[0].Code.ToString())], read.Input.MessagePartners);
        Assert.Single(read.Input.Threads);
        Assert.Equal(state.Seats[0].Code.ToString(), read.Input.Threads[0].SideCode);
        Assert.Null(read.Input.Sides.First(side => side.Code == state.Seats[2].Code.ToString()).Stance);
        Assert.Equal(3, all.Addressable.Length);
        Assert.Empty(all.Input.MessagePartners);
    }

    /// <summary>The standings body names the places, and a seat that is out has none.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases about the standings text: the body for a status, and no standings when there is no status.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The table and the place line for an active seat, and no text for a knocked out seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStandingsBodyNamesThePlacesAndASeatThatIsOutHasNone()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        SeatId own = state.Seats[1].Id;

        string? body = AgentWars.Core.Briefings.Campaign.ScenarioProgressSection.StandingsBody(AgentWars.Core.Briefings.CommanderView.For(map, state, own));
        string? knockedOut = AgentWars.Core.Briefings.Campaign.ScenarioProgressSection.StandingsBody(AgentWars.Core.Briefings.CommanderView.For(map, DiplomacyMatches.KnockOut(state, own), own));

        Assert.StartsWith("| Place | Side | Code | City hexes |\n| --- | --- | --- | --- |\n", body, StringComparison.Ordinal);
        Assert.Contains("City hexes are counted by the game. Your place:", body, StringComparison.Ordinal);
        Assert.Contains("This match has no turn limit.", body, StringComparison.Ordinal);
        Assert.Null(knockedOut);
    }
}
