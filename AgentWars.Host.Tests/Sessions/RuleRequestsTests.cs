using System.Text;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Campaign;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks the change of the victory rule, the turn limit and the bonuses during a match.</summary>
/// <remarks>
/// <para>Purpose: The host seat edits the rules while it plans a turn, the others read the new values from their views, and a bad value changes nothing.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Each option changes for every client, a limit in the past is refused, and only the host seat or the local observer of an all-AI match may change them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RuleRequestsTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A request that changes every option.</summary>
    /// <remarks>
    /// <para>Purpose: Each value differs from a new match's, so a missed one shows.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The limit rule at 30 turns, with the bonuses Off, High, Default and Off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ChangeRulesRequest Everything() => new(VictoryRule.MostCityHexesAtTurnLimit, 30, new MatchBonusLevels(BonusLevel.Off, BonusLevel.High, BonusLevel.Low, BonusLevel.Off));

    /// <summary>Sets the turn of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test change the rules late in a match.</para>
    /// <para>When to use: As the harness's prepare step.</para>
    /// <para>Expected outcome: The state at the turn, with the rule given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn.</param>
    /// <param name="victory">The victory settings.</param>
    private static Func<MatchState, MatchState> AtTurn(int turn, VictorySettings victory) => state => state with { TurnNumber = turn, Settings = state.Settings with { Victory = victory } };

    /// <summary>The host seat changes each option and every client reads it.</summary>
    /// <remarks>
    /// <para>Purpose: The rule, the limit and the four bonuses change, and the size, the fog and the starting month do not.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Both seats' views and the stored state hold the new values. Only the host seat's view offers the change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>A task that ends with the test.</returns>
    [Fact]
    public async Task TheHostSeatChangesEveryOptionAndEveryClientReadsIt()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        SeatViewUpdate before = await host.WaitForViewAsync(_ => true);

        await host.SendAsync(Everything());
        SeatViewUpdate hostView = await host.WaitForViewAsync(update => update.View.Settings.Victory.TurnLimit == 30);
        SeatViewUpdate otherView = await other.WaitForViewAsync(update => update.View.Settings.Victory.TurnLimit == 30);

        MatchSettings now = otherView.View.Settings;
        Assert.Equal(VictoryRule.MostCityHexesAtTurnLimit, now.Victory.Rule);
        Assert.Equal(new MatchBonuses(BonusLevel.Off, BonusLevel.High, BonusLevel.Low, BonusLevel.Off, before.View.Settings.Bonuses.StartMonth), now.Bonuses);
        Assert.Equal(before.View.Settings.Size, now.Size);
        Assert.Equal(before.View.Settings.FogOfWar, now.FogOfWar);
        Assert.Equal(now, hostView.View.Settings);
        Assert.Equal(now, harness.Match.State.Settings);
        Assert.True(hostView.CanChangeOptions);
        Assert.False(otherView.CanChangeOptions);
    }

    /// <summary>A rule change keeps the step losses option as the match was created with it.</summary>
    [Fact]
    public async Task ARuleChangeKeepsStepLosses()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1, prepare: state => state with { Settings = state.Settings with { StepLosses = true } });
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Everything());
        SeatViewUpdate changed = await host.WaitForViewAsync(update => update.View.Settings.Victory.TurnLimit == 30);

        Assert.True(changed.View.Settings.StepLosses);
    }

    /// <summary>Deathmatch drops the limit.</summary>
    /// <remarks>
    /// <para>Purpose: The limit belongs to the other rule only, as at the start of a match.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The limit is null although the request names one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>A task that ends with the test.</returns>
    [Fact]
    public async Task DeathmatchHasNoLimit()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 2, hostSeat: 1, prepare: AtTurn(1, new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 50)));
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Everything() with { Rule = VictoryRule.LastSideStanding });
        SeatViewUpdate view = await host.WaitForViewAsync(update => update.View.Settings.Victory.Rule == VictoryRule.LastSideStanding);

        Assert.Null(view.View.Settings.Victory.TurnLimit);
    }

    /// <summary>A limit before the current turn is refused, and one equal to it is not.</summary>
    /// <remarks>
    /// <para>Purpose: The match ends after the turn that reaches the limit resolves, so the current turn is still a real choice.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Limit 20 at turn 30 is refused with the reason and changes nothing, and limit 30 is accepted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>A task that ends with the test.</returns>
    [Fact]
    public async Task ALimitInThePastIsRefusedAndTheCurrentTurnIsNot()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 2, hostSeat: 1, prepare: AtTurn(30, new VictorySettings(VictoryRule.LastSideStanding, null)));
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Everything() with { TurnLimit = 20 });
        RequestRejected refused = await host.WaitForAsync<RequestRejected>(_ => true);
        Assert.Equal(RejectionReason.InvalidOptions, refused.Reason);
        Assert.Contains("earlier than the current turn, 30", refused.Detail, StringComparison.Ordinal);
        Assert.Equal(VictoryRule.LastSideStanding, harness.Match.State.Settings.Victory.Rule);

        await host.SendAsync(Everything());
        await host.WaitForViewAsync(update => update.View.Settings.Victory.TurnLimit == 30);
        Assert.Equal(30, harness.Match.State.Settings.Victory.TurnLimit);
    }

    /// <summary>The rule changed on the last turn counts for the resolution of that turn.</summary>
    /// <remarks>
    /// <para>Purpose: A match at its limit ends when the turn resolves, unless the host seat took the limit away first.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: With the change the match goes on to the next turn, and without it the match ends with a result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>A task that ends with the test.</returns>
    [Fact]
    public async Task TheRuleChangedOnTheLastTurnCountsForItsResolution()
    {
        var limit = new VictorySettings(VictoryRule.MostCityHexesAtTurnLimit, 20);
        await using (var kept = new SessionTestHarness(maps.Map, "HAA", turnLimit: 100, hostSeat: 1, prepare: AtTurn(20, limit)))
        {
            TestClient host = await kept.ConnectSeatedClientAsync(1);
            await host.SendAsync(new ReadyRequest(20, OrderSet.Empty));
            await host.WaitForAsync<MatchEnded>(_ => true);
            Assert.Equal(GameEndReason.TurnLimit, kept.Match.State.Result?.Reason);
        }

        await using var changed = new SessionTestHarness(maps.Map, "HAA", turnLimit: 100, hostSeat: 1, prepare: AtTurn(20, limit));
        TestClient changer = await changed.ConnectSeatedClientAsync(1);
        await changer.SendAsync(Everything() with { Rule = VictoryRule.LastSideStanding });
        await changer.WaitForViewAsync(update => update.View.Settings.Victory.Rule == VictoryRule.LastSideStanding);
        await changer.SendAsync(new ReadyRequest(20, OrderSet.Empty));
        await changer.WaitForViewAsync(update => update.View.TurnNumber == 21);

        Assert.Null(changed.Match.State.Result);
    }

    /// <summary>A value that no list offers is refused and changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Every option is a closed set, and an unlisted value is refused and not replaced by a default.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Each bad request gets the invalid options reason, and the settings are as they were.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>A task that ends with the test.</returns>
    [Fact]
    public async Task AValueThatNoListOffersIsRefused()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        MatchSettings before = harness.Match.State.Settings;
        ChangeRulesRequest[] bad =
        [
            Everything() with { Rule = (VictoryRule)99 },
            Everything() with { TurnLimit = 25 },
            Everything() with { TurnLimit = null },
            Everything() with { Bonuses = new MatchBonusLevels((BonusLevel)9, BonusLevel.Off, BonusLevel.Off, BonusLevel.Off) },
            Everything() with { Bonuses = new MatchBonusLevels(BonusLevel.Off, BonusLevel.Off, BonusLevel.Off, (BonusLevel)(-1)) },
            Everything() with { Bonuses = null! },
        ];

        foreach (ChangeRulesRequest request in bad)
        {
            await host.SendAsync(request);
            RequestRejected refused = await host.WaitForAsync<RequestRejected>(_ => true);
            Assert.Equal(RejectionReason.InvalidOptions, refused.Reason);
        }

        Assert.Equal(before, harness.Match.State.Settings);
    }

    /// <summary>Another seat, a client with no seat, and a socket's observer are refused.</summary>
    /// <remarks>
    /// <para>Purpose: Only the host seat, or the local observer of a match with no human seat, may change the rules.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Each gets the not-host-seat reason and nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>A task that ends with the test.</returns>
    [Fact]
    public async Task ASecondHumanAClientWithNoSeatAndASocketObserverAreRefused()
    {
        await using (var humans = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1))
        {
            TestClient other = await humans.ConnectSeatedClientAsync(2);
            TestClient bystander = await humans.ConnectClientAsync();
            await other.SendAsync(Everything());
            Assert.Equal(RejectionReason.NotHostSeat, (await other.WaitForAsync<RequestRejected>(_ => true)).Reason);
            await bystander.SendAsync(Everything());
            Assert.Equal(RejectionReason.NotHostSeat, (await bystander.WaitForAsync<RequestRejected>(_ => true)).Reason);
            Assert.NotEqual(30, humans.Match.State.Settings.Victory.TurnLimit);
        }

        await using var allAi = new SessionTestHarness(maps.Map, "AAA", turnLimit: 2, waitsForObserver: true);
        TestClient watcher = await allAi.ConnectClientAsync();
        await watcher.SendAsync(new ObserveRequest(null));
        ObserverViewUpdate view = await watcher.WaitForAsync<ObserverViewUpdate>(_ => true);
        await watcher.SendAsync(Everything());

        Assert.False(view.CanChangeOptions);
        Assert.Equal(RejectionReason.NotHostSeat, (await watcher.WaitForAsync<RequestRejected>(_ => true)).Reason);
        Assert.NotEqual(30, allAi.Match.State.Settings.Victory.TurnLimit);
    }

    /// <summary>The local observer of an all-AI match counts as the host.</summary>
    /// <remarks>
    /// <para>Purpose: With no human seat there is no host seat, and the reference's watcher can change options.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The local observer's views say it may change options, and both requests are accepted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>A task that ends with the test.</returns>
    [Fact]
    public async Task TheLocalObserverOfAnAllAiMatchMayChangeBothKinds()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 2, waitsForObserver: true);
        TestClient watcher = await harness.ConnectLocalClientAsync();
        await watcher.SendAsync(new ObserveRequest(null));
        ObserverViewUpdate view = await watcher.WaitForAsync<ObserverViewUpdate>(_ => true);

        await watcher.SendAsync(Everything());
        ObserverViewUpdate rules = await watcher.WaitForAsync<ObserverViewUpdate>(update => update.View.Settings.Victory.TurnLimit == 30);
        await watcher.SendAsync(new ChangeOptionsRequest(false, AgentWars.Core.Diplomacy.AgreementOptions.Default));
        ObserverViewUpdate messages = await watcher.WaitForAsync<ObserverViewUpdate>(update => !update.View.Settings.Diplomacy.AiMessages);

        Assert.True(view.CanChangeOptions);
        Assert.True(rules.CanChangeOptions);
        Assert.Equal(30, messages.View.Settings.Victory.TurnLimit);
    }

    /// <summary>A prompt quotes the new turn limit.</summary>
    /// <remarks>
    /// <para>Purpose: Prompts read the settings of the live state, so a commander told of a turn limit hears the new one.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The standings section says the match ends after turn 30 once the limit was set to 30, and says there is no limit before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>A task that ends with the test.</returns>
    [Fact]
    public async Task AStandingsSectionQuotesTheNewLimit()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        SeatId ai = new(2);
        string before = ScenarioProgressSection.Build(CommanderView.For(maps.Map, harness.Match.State, ai));

        await host.SendAsync(Everything());
        await host.WaitForViewAsync(update => update.View.Settings.Victory.TurnLimit == 30);
        string after = ScenarioProgressSection.Build(CommanderView.For(maps.Map, harness.Match.State, ai));

        Assert.Contains("no turn limit", before, StringComparison.Ordinal);
        Assert.Contains("The match ends after turn 30", after, StringComparison.Ordinal);
    }

    /// <summary>The request round trips through the codec and refuses an unknown word.</summary>
    /// <remarks>
    /// <para>Purpose: The request travels over a socket as JSON.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The request decodes to the same value, the names are as documented, and an unknown level fails to decode.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRequestRoundTripsThroughTheCodec()
    {
        ChangeRulesRequest request = Everything();
        string text = Encoding.UTF8.GetString(MessageCodec.Encode<ClientMessage>(request));

        Assert.Equal(request, MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes(text)));
        Assert.Contains("\"kind\":\"changeRules\"", text, StringComparison.Ordinal);
        Assert.Contains("\"origin\":\"off\"", text, StringComparison.Ordinal);
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes(text.Replace("\"high\"", "\"loud\"", StringComparison.Ordinal))));
    }
}
