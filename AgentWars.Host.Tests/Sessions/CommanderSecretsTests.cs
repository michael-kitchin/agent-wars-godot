using System.Collections.Immutable;
using System.Text;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests that no AI side ever gets another side's strategy note, while every human does.</summary>
/// <remarks>
/// <para>Purpose: A commander's strategy note is its own plan. Every human client reads it, and no AI side may read another side's, in a prompt, a briefing, a talk prompt, the result of a tool or a view.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderSecretsTests
{
    /// <summary>The global map, loaded once.</summary>
    /// <remarks>
    /// <para>Purpose: A match of two humans and three AI sides needs a map that takes five sides, which Western Europe does not.</para>
    /// <para>When to use: By the tests below, through <see cref="Map"/>.</para>
    /// <para>Expected outcome: The map, loaded on first use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Lazy<GameMap> Global = new(() => GameMapLoader.Load(PackFolder.Root(), "global"));

    /// <summary>The map of every match here.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the lazily loaded map.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The global map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static GameMap Map => Global.Value;

    /// <summary>The text that stands for a secret strategy.</summary>
    /// <remarks>
    /// <para>Purpose: A marker that no prompt or view holds by chance.</para>
    /// <para>When to use: In the strategy note of one AI seat.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Marker = "ZEBRA-PLAN-7f3a9c-ATTACK-THE-NORTH";

    /// <summary>The text of a line between two AI sides.</summary>
    /// <remarks>
    /// <para>Purpose: A marker for the second secret: what two AI sides write to each other, which every human reads and no third AI side does.</para>
    /// <para>When to use: In the line from seat 3 to seat 4.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Whisper = "OTTER-WHISPER-51bd-HOLD-THE-BRIDGE";

    /// <summary>The text of the terms of an agreement between two AI sides.</summary>
    /// <remarks>
    /// <para>Purpose: A marker for a secret of the relations: every human reads it, and an AI side reads only what its own commander diplomacy gives it.</para>
    /// <para>When to use: In the agreement and the stance of seat 3.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string TermsMarker = "QUAIL-TERMS-90ae-NO-ENTRY";

    /// <summary>The text of the reason and intent of that agreement.</summary>
    /// <remarks>
    /// <para>Purpose: A marker for a secret of the relations: every human reads it, and an AI side reads only what its own commander diplomacy gives it.</para>
    /// <para>When to use: In the agreement and the stance of seat 3.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string ReasonMarker = "FERRET-REASON-2c71-WE-WILL-BREAK-IT";

    /// <summary>The text of the reason of the decision to break it.</summary>
    /// <remarks>
    /// <para>Purpose: A marker for a secret of the relations: every human reads it, and an AI side reads only what its own commander diplomacy gives it.</para>
    /// <para>When to use: In the agreement and the stance of seat 3.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string DecisionMarker = "HERON-DECISION-77d0-BREAK-AT-DAWN";

    /// <summary>The text of the written reason of a stance that only seat 3 has.</summary>
    /// <remarks>
    /// <para>Purpose: A marker for a secret of the relations: every human reads it, and an AI side reads only what its own commander diplomacy gives it.</para>
    /// <para>When to use: In the agreement and the stance of seat 3.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string StanceMarker = "MOLE-STANCE-4be2-THEY-ARE-LIARS";

    /// <summary>The AI seat that holds the marker.</summary>
    /// <remarks>
    /// <para>Purpose: Names the seat whose note must stay its own.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Owner = new(3);

    /// <summary>Opens a match whose seat 3 has a secret note.</summary>
    /// <remarks>
    /// <para>Purpose: The state that every check reads from.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A state on turn 2 in which the seat holds the marker in its strategy note of turn 1, declared the strangle posture, has written a line to seat 4, holds an active agreement with it that it decided to break, and is hostile to it, each with its own text, and in which the history of those is recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatCode">The seats, H for human and A for AI.</param>
    private static MatchState Secret(string seatCode)
    {
        MatchState opening = new HostedMatch(Map, SessionTestHarness.SeatsFor(seatCode), 1, new SeededRandomSources()).State;
        MatchState written = opening.WithSeat(Owner, seat => seat with { Memory = seat.Memory with { TurnNotes = [new TurnNote(1, "Plan: " + Marker) { MessageText = "note " + Marker }], Posture = new StoredPosture(Posture.Strangle, 1) } });
        var row = new SideAgreement(0, Owner, new SeatId(4), AgreementKind.NonAggression, 1, 8) { Terms = TermsMarker, Status = AgreementStatus.Active, Intent = AgreementIntent.PlanToBreak, Reason = ReasonMarker };
        (MatchDiplomacy diplomacy, SideAgreement stored) = AgreementRecords.Insert(MessageRules.AddSent(written.Diplomacy, Owner, new SeatId(4), Whisper, 1).Diplomacy, row);
        diplomacy = AgreementRecords.SetDecision(diplomacy, stored.Id, AgreementDecision.Break, DecisionMarker, 1).Diplomacy;
        diplomacy = diplomacy with { Stances = [new SideStance(Owner, new SeatId(4), Stance.Hostile, StanceMarker, 1) { Trust = 0, Threat = 4 }] };
        MatchState next = written with { TurnNumber = 2, Diplomacy = diplomacy };
        RelationsHistory history = RelationsRecorder.Changed(next.Relations, written, next)
            .Put(new StanceEntry(Owner, new SeatId(4), 1, Stance.Hostile, 1) { Trust = 0, Threat = 4 })
            .Put(new PostureEntry(Owner, 1, Posture.Strangle, true, false));
        return next with { Relations = history };
    }

    /// <summary>Makes the arguments that each tool is called with.</summary>
    /// <remarks>
    /// <para>Purpose: Runs every tool of the catalog with arguments that fit the reading seat, so a result is a real answer and not an error.</para>
    /// <para>When to use: By <see cref="Everything"/>.</para>
    /// <para>Expected outcome: One argument text for each tool of the catalog, and a failure naming any tool that has none, so a tool added later is covered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The reading seat's workspace.</param>
    private static Dictionary<string, string> Arguments(ConsultWorkspace workspace)
    {
        MatchUnit unit = workspace.View.Units.First(candidate => candidate.Owner.Seat == workspace.Seat);
        string id = unit.Id.ToString();
        string code = workspace.View.Codes.Code(unit.Cell);
        return new()
        {
            ["plan_route"] = $"{{\"unitId\":\"{id}\",\"destination\":\"{code}\"}}",
            ["check_distance"] = $"{{\"from\":\"{code}\",\"to\":\"{code}\",\"unitType\":\"infantry\"}}",
            ["get_map"] = $"{{\"center\":\"{code}\",\"radius\":8}}",
            ["rules"] = "{\"topic\":\"movement\"}",
            ["assess_unit"] = $"{{\"unitId\":\"{id}\",\"radius\":8}}",
            ["assess_hex"] = $"{{\"position\":\"{code}\"}}",
            ["estimate_combat"] = $"{{\"engagementType\":\"ranged\",\"attackers\":{{\"unitIds\":[\"{id}\"]}},\"targetHex\":\"{code}\"}}",
            ["memory_read"] = "{\"all\":true}",
            ["query_orders"] = "{\"all\":true}",
            ["query_production"] = "{\"all\":true}",
            ["set_build_queue"] = $"{{\"hex\":\"{code}\",\"unitType\":\"infantry\",\"count\":1}}",
            ["query_mercenaries"] = "{}",
            ["hire_mercenaries"] = "{}",
        };
    }

    /// <summary>Writes everything that an AI commander is told in one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Collects the situation prompt with its briefing and system text, the talk prompts, and the result of every tool of the catalog for one seat.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The texts, labelled, in the order a consultation reads them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="seat">The reading seat.</param>
    private static List<(string Label, string Text)> Everything(MatchState state, SeatId seat)
    {
        List<(string Label, string Text)> texts = [];
        var workspace = new ConsultWorkspace(Map, ConsultPreparation.Prepare(Map, state, seat, true), seat);
        ConsultMessages prompt = ConsultPrompt.Build(workspace, new ConsultSettings());
        texts.Add(("system prompt", prompt.System));
        texts.AddRange(prompt.Users.Select((text, index) => ($"situation {index}", text)));
        TalkPromptRead talk = TalkPromptReader.Read(Map, state, seat);
        texts.Add(("talk system prompt", TalkSystemText.Build(talk.Input)));
        texts.Add(("talk situation", TalkPromptText.Situation(talk.Input)));
        HashSet<string> all = [.. ToolGroups.AllNames()];
        Dictionary<string, string> arguments = Arguments(workspace);
        Assert.Empty(all.Except(arguments.Keys));
        foreach (string name in all.Order(StringComparer.Ordinal))
        {
            texts.Add(($"result of {name}", ToolRunner.Run(workspace, all, name, arguments[name])));
        }

        foreach (string topic in RulesTool.Topics)
        {
            texts.Add(($"rules {topic}", ToolRunner.Run(workspace, all, "rules", $"{{\"topic\":\"{topic}\"}}")));
        }

        Assert.True(texts.Count(text => text.Label.StartsWith("result of ", StringComparison.Ordinal) && !text.Text.StartsWith("{\"status\":\"error\"", StringComparison.Ordinal)) >= 8, string.Join(" | ", texts.Where(text => text.Label.StartsWith("result of ", StringComparison.Ordinal)).Select(text => text.Label + ": " + text.Text[..Math.Min(70, text.Text.Length)])));
        return texts;
    }

    /// <summary>Checks one state: no other AI seat reads the marker, and no view holds it.</summary>
    /// <remarks>
    /// <para>Purpose: The shared body of the tests below.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: No text of an AI seat other than the owner holds the marker, the owner's own talk prompt does, and no view of any seat, nor the view of every side, holds it as JSON.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    private static void AssertSecret(MatchState state)
    {
        int others = 0;
        foreach (MatchSeat seat in state.Seats.Where(candidate => candidate.Kind == SeatKind.Ai && candidate.IsActive && candidate.Id != Owner))
        {
            others++;
            foreach ((string label, string text) in Everything(state, seat.Id))
            {
                Assert.False(text.Contains(Marker, StringComparison.Ordinal), $"{seat.Id}: {label} holds another side's strategy note");
                Assert.False(seat.Id.Number != 4 && text.Contains(Whisper, StringComparison.Ordinal), $"{seat.Id}: {label} holds a line between two other sides");
                Assert.False(seat.Id.Number != 4 && text.Contains(TermsMarker, StringComparison.Ordinal), $"{seat.Id}: {label} holds the terms of an agreement between two other sides");
                foreach (string secret in new[] { ReasonMarker, DecisionMarker, StanceMarker })
                {
                    Assert.False(text.Contains(secret, StringComparison.Ordinal), $"{seat.Id}: {label} holds a reason that only its writer may read");
                }
            }
        }

        Assert.True(others >= 1);
        string own = string.Join('\n', Everything(state, Owner).Select(entry => entry.Text));
        Assert.True(own.Contains(TermsMarker, StringComparison.Ordinal), "own terms");
        Assert.True(own.Contains(StanceMarker, StringComparison.Ordinal), "own stance");
        Assert.Contains(Marker, TalkSystemText.Build(TalkPromptReader.Read(Map, state, Owner).Input) + TalkPromptText.Situation(TalkPromptReader.Read(Map, state, Owner).Input), StringComparison.Ordinal);
        foreach (MatchSeat seat in state.Seats)
        {
            MatchView view = MatchViewProjection.For(Map, state, seat.Id);
            string json = Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(new SeatViewUpdate(view, [])));
            AssertNoSecret(json);
        }

        string everySide = Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(new ObserverViewUpdate(AllSidesView.For(Map, state), null, [])));
        AssertNoSecret(everySide);
    }

    /// <summary>Fails when a text holds any of the secrets.</summary>
    /// <remarks>
    /// <para>Purpose: A view never holds a strategy note, a line between two AI sides, or the terms, reasons and decisions of an agreement.</para>
    /// <para>When to use: By <see cref="AssertSecret"/>, for each view.</para>
    /// <para>Expected outcome: Passes when none of the markers is in the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="json">The encoded view.</param>
    private static void AssertNoSecret(string json)
    {
        foreach (string secret in new[] { Marker, Whisper, TermsMarker, ReasonMarker, DecisionMarker, StanceMarker })
        {
            Assert.DoesNotContain(secret, json, StringComparison.Ordinal);
        }
    }

    /// <summary>Waits until the host has answered everything sent so far.</summary>
    /// <remarks>
    /// <para>Purpose: A rejected claim sends no view, so every message before it has arrived.</para>
    /// <para>When to use: Before reading what a client received.</para>
    /// <para>Expected outcome: The client has everything the host sent before the barrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static async Task BarrierAsync(TestClient client)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(3)));
        await client.WaitForAsync<RequestRejected>(_ => true);
    }

    /// <summary>Two humans and three AI sides, one of them with a secret note.</summary>
    /// <remarks>
    /// <para>Purpose: The user's rule: no AI side ever gets another side's strategy note.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No prompt, briefing, talk prompt, tool result or view of anyone else holds the marker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoOtherAiSideReadsAStrategyNoteInAnyPromptToolOrView()
    {
        AssertSecret(Secret("HHAAA"));
    }

    /// <summary>The same checks with one human knocked out.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out human must not open the notes to the AI sides either.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSecretHoldsAfterAHumanIsKnockedOut()
    {
        MatchState state = Secret("HHAAA");
        state = KnockoutConsequences.Apply(state.WithSeat(new SeatId(1), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(1));

        AssertSecret(state);
    }

    /// <summary>The same checks with one AI side knocked out.</summary>
    /// <remarks>
    /// <para>Purpose: The notes of a side that is out stay its own as well.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No difference, and the side that is out has no prompt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSecretHoldsAfterAnAiSideIsOut()
    {
        MatchState state = Secret("HHAAA");
        state = KnockoutConsequences.Apply(state.WithSeat(new SeatId(5), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(5));

        AssertSecret(state);
    }

    /// <summary>The same checks with no human seat.</summary>
    /// <remarks>
    /// <para>Purpose: An observer sees every side and still no AI side gets the note.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No difference, and the view of every side does not hold it either.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSecretHoldsInAnAllAiMatchWithAnObserver()
    {
        AssertSecret(Secret("AAAA"));
    }

    /// <summary>The humans get what the AI sides do not.</summary>
    /// <remarks>
    /// <para>Purpose: The note goes to every human client, in a message of its own.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Both humans, a knocked-out human who observes and nothing for the views.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task EveryHumanClientHasTheNoteWhileNoAiSideDoes()
    {
        MatchState state = Secret("HHAAA");
        await using var harness = new SessionTestHarness(Map, "HHAAA", turnLimit: 3, prepare: _ => state);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient second = await harness.ConnectSeatedClientAsync(2);
        await BarrierAsync(first);
        await BarrierAsync(second);

        foreach (TestClient client in new[] { first, second })
        {
            CommanderWords line = Assert.Single(client.Received.OfType<CommanderWordsUpdate>().SelectMany(update => update.Lines));
            Assert.Equal(("Plan: " + Marker, Owner), (line.Strategy, line.From));
            Assert.Contains(Whisper, client.Received.OfType<MessagesUpdate>().SelectMany(update => update.Messages).Select(message => message.Text));
            RelationsHistory relations = client.Received.OfType<RelationsUpdate>().Aggregate(RelationsHistory.Empty, (store, update) => (update.IsRestart ? RelationsHistory.Empty : store).Merge(update.Records()));
            AgreementVersion version = Assert.Single(relations.Versions);
            Assert.Equal((TermsMarker, ReasonMarker, AgreementIntent.PlanToBreak), (version.Terms, version.Intention.Reason, version.Intention.Intent));
            Assert.Equal(DecisionMarker, Assert.Single(relations.Verdicts).Reason);
            Assert.Equal((Stance.Hostile, 0, 4), (relations.Stances[0].Stance, relations.Stances[0].Trust, relations.Stances[0].Threat));
            Assert.Equal(Posture.Strangle, relations.Postures.First(entry => entry.TurnNumber == 1).Posture);
            Assert.DoesNotContain(StanceMarker, string.Join('\n', client.Received.Select(message => Encoding.UTF8.GetString(MessageCodec.Encode(message)))), StringComparison.Ordinal);
        Assert.Contains(Whisper, client.Received.OfType<MessagesUpdate>().SelectMany(update => update.Messages).Select(message => message.Text));
            Assert.DoesNotContain(Marker, string.Join('\n', client.Received.OfType<SeatViewUpdate>().Select(update => Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(update)))), StringComparison.Ordinal);
        }
    }

    /// <summary>Another side's posture changes nothing that a third AI side is given.</summary>
    /// <remarks>
    /// <para>Purpose: A posture has no marker text, so it is held to the rule by comparing what a third AI side reads when the posture is one thing and when it is another.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Every prompt, briefing, talk prompt and tool result of seat 5 is the same text whether seat 3 declared strangle or maritime.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherSidesPostureChangesNothingAThirdAiSideIsGiven()
    {
        MatchState strangle = Secret("HHAAA");
        MatchState maritime = strangle.WithSeat(Owner, seat => seat with { Memory = seat.Memory with { Posture = new StoredPosture(Posture.Maritime, 1) } });
        maritime = maritime with { Relations = maritime.Relations.Put(new PostureEntry(Owner, 1, Posture.Maritime, true, true)) };

        Assert.Equal(Everything(strangle, new SeatId(5)), Everything(maritime, new SeatId(5)));
    }
}
