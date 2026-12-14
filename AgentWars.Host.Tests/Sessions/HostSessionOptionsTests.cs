using System.Collections.Concurrent;
using AgentWars.Core.Briefings;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests the change of the options for messages and agreements during a match.</summary>
/// <remarks>
/// <para>Purpose: Proves that only the holder of the host seat changes them, in any phase of that seat and also while it observes, that every client then sees them, that agreements over a lowered allowance close, that a round of talks and a consultation that are out follow the new options, and that the file holds the new values. It covers the cases of the reference's handler that concern these options.</para>
/// <para>When to use: Run with the session tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the matches are played on.</param>
public sealed class HostSessionOptionsTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The orders reply that a model seat gives.</summary>
    private const string Orders = """{"strategy":"Hold.","propaganda":"","orders":[]}""";

    /// <summary>The orders reply that breaks the first agreement.</summary>
    private const string BreakingOrders = """{"strategy":"Hold.","propaganda":"","orders":[],"agreementDecisions":[{"id":1,"decision":"break","reason":"Changed my mind."}]}""";

    /// <summary>Tells whether a request is the call for a talk and not for orders.</summary>
    /// <remarks>
    /// <para>Purpose: A fake service must tell the two calls apart.</para>
    /// <para>When to use: In the scripts of the fake service.</para>
    /// <para>Expected outcome: True for the talk call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    private static bool IsTalk(ChatRequest request) => request.Messages[^1]["content"]!.GetValue<string>().Contains("# Diplomacy: turn", StringComparison.Ordinal);

    /// <summary>Tells which AI seat a request is for.</summary>
    /// <remarks>
    /// <para>Purpose: A fake service answers each seat by itself.</para>
    /// <para>When to use: In the scripts of the fake service.</para>
    /// <para>Expected outcome: The seat's number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state, for the home names.</param>
    /// <param name="request">The request.</param>
    private static int SeatOf(MatchState state, ChatRequest request) =>
        state.Seats.First(seat => seat.Kind == SeatKind.Ai && request.Messages[0]["content"]!.GetValue<string>().Contains($"commander of {seat.Home.DisplayName} in", StringComparison.Ordinal)).Id.Number;

    /// <summary>Stores active agreements between an AI seat and the first seat.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a case agreements that a lowered allowance can close, or that a decision can break.</para>
    /// <para>When to use: As the <c>prepare</c> of a harness.</para>
    /// <para>Expected outcome: One active agreement of each given kind, numbered from 1, from seat 2 to seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The kinds of the agreements.</param>
    private static Func<MatchState, MatchState> WithAgreements(params AgreementKind[] kinds) => state =>
    {
        MatchDiplomacy diplomacy = state.Diplomacy;
        foreach (AgreementKind kind in kinds)
        {
            diplomacy = AgreementRecords.Insert(diplomacy, new SideAgreement(0, new SeatId(2), new SeatId(1), kind, 1, 20)
            {
                Terms = "Quiet.",
                Reason = "Quiet.",
                Status = AgreementStatus.Active,
                Intent = AgreementIntent.Keep,
            }).Diplomacy;
        }

        return state with { Diplomacy = diplomacy };
    };

    /// <summary>Waits until the host has handled everything that the client sent before.</summary>
    /// <remarks>
    /// <para>Purpose: A claim by a client that holds a seat is rejected, so the rejection shows that earlier work is done.</para>
    /// <para>When to use: Before a test reads the state of the match.</para>
    /// <para>Expected outcome: The rejection has arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">A client that holds a seat.</param>
    /// <param name="seat">The seat it holds.</param>
    private static async Task BarrierAsync(TestClient client, int seat)
    {
        await client.SendAsync(new ClaimSeatRequest(new SeatId(seat)));
        await client.WaitForAsync<RequestRejected>(_ => true);
    }

    /// <summary>The options of a change that turns AI messages off and one allowance down.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the cases one request that changes everything it can.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: AI messages off, and the allowance for no-entry zones off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ChangeOptionsRequest Lowering() => new(false, AgreementOptions.Default with { NoEntryZone = AgreementAllowance.Off });

    /// <summary>The host seat changes the options, and every client sees them with its own flag.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the handler's case of a valid request that is written once. Every client gets a new view, the two options that are fixed at the start do not change, and the file holds the new values after the next turn.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Both clients see the new settings, only the host's flag is set, the fixed options are as before, and the stored state of the next turn has the new values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheHostSeatChangesTheOptionsAndEveryClientSeesThem()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1, prepare: state => state with { Settings = state.Settings with { Diplomacy = state.Settings.Diplomacy with { KnockedOutMayMessage = true } } });
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        SeatViewUpdate before = await host.WaitForViewAsync(_ => true);

        await host.SendAsync(Lowering());
        SeatViewUpdate hostView = await host.WaitForViewAsync(update => !update.View.Settings.Diplomacy.AiMessages);
        SeatViewUpdate otherView = await other.WaitForViewAsync(update => !update.View.Settings.Diplomacy.AiMessages);
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await other.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.WaitForViewAsync(update => update.View.TurnNumber == 2);

        Assert.True(before.View.Settings.Diplomacy.AiMessages);
        Assert.True(hostView.CanChangeOptions);
        Assert.False(otherView.CanChangeOptions);
        Assert.Equal(AgreementAllowance.Off, otherView.View.Settings.Diplomacy.Agreements.NoEntryZone);
        Assert.Equal(before.View.Settings.Diplomacy.KnockedOutMayMessage, otherView.View.Settings.Diplomacy.KnockedOutMayMessage);
        Assert.Equal(before.View.Settings.Diplomacy.RevealDirectMessages, otherView.View.Settings.Diplomacy.RevealDirectMessages);
        DiplomacySettings stored = harness.Store.States[^1].Settings.Diplomacy;
        Assert.False(stored.AiMessages);
        Assert.Equal(AgreementAllowance.Off, stored.Agreements.NoEntryZone);
        Assert.True(stored.KnockedOutMayMessage);
    }

    /// <summary>Another seat, a client with no seat and a vacant host seat cannot change the options.</summary>
    /// <remarks>
    /// <para>Purpose: Only the holder of the host seat may. While that seat is vacant nobody holds it.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Each is refused as not the host seat, and the options are as before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnotherSeatAndAClientWithNoSeatAreRefusedAndSoIsEveryoneWhileTheHostSeatIsVacant()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient bystander = await harness.ConnectClientAsync();
        TestClient other = await harness.ConnectSeatedClientAsync(2);

        await other.SendAsync(Lowering());
        RequestRejected fromOther = await other.WaitForAsync<RequestRejected>(_ => true);
        await bystander.SendAsync(Lowering());
        RequestRejected fromBystander = await bystander.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.NotHostSeat, fromOther.Reason);
        Assert.Equal(RejectionReason.NotHostSeat, fromBystander.Reason);
        Assert.True(harness.Match.State.Settings.Diplomacy.AiMessages);
        Assert.Equal(AgreementOptions.Default, harness.Match.State.Settings.Diplomacy.Agreements);
    }

    /// <summary>A watcher of a match with no human seat cannot change the options.</summary>
    /// <remarks>
    /// <para>Purpose: A match with no human has no host seat.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The request is refused as not from the host seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AWatcherWithoutTheHostSeatIsRefused()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 2, waitsForObserver: true);
        TestClient watcher = await harness.ConnectClientAsync();
        await watcher.SendAsync(new ObserveRequest(null));
        ObserverViewUpdate view = await watcher.WaitForAsync<ObserverViewUpdate>(_ => true);

        await watcher.SendAsync(Lowering());
        RequestRejected refused = await watcher.WaitForAsync<RequestRejected>(_ => true);

        Assert.False(view.CanChangeOptions);
        Assert.Equal(RejectionReason.NotHostSeat, refused.Reason);
    }

    /// <summary>The host seat changes the options while Ready, and while knocked out and observing.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's player may change them at any time of the planning, so the host seat's Ready or loss changes nothing. A knocked-out host that observes still holds its seat.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A Ready host's request is accepted, and a knocked-out observing host gets an observer view with its flag and the new settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheHostSeatChangesThemWhileReadyAndWhileKnockedOutAndObserving()
    {
        await using (var ready = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1))
        {
            TestClient host = await ready.ConnectSeatedClientAsync(1);
            await ready.ConnectSeatedClientAsync(2);
            await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
            await host.SendAsync(Lowering());
            await host.WaitForViewAsync(update => !update.View.Settings.Diplomacy.AiMessages);
        }

        await using var fallen = new SessionTestHarness(maps.Map, "HAA", turnLimit: 2, hostSeat: 1, waitsForObserver: true, prepare: state => KnockoutConsequences.Apply(state.WithSeat(new SeatId(1), seat => seat with { Knockout = new SeatKnockout(1, null, []) }), new SeatId(1)));
        TestClient observer = await fallen.ConnectSeatedClientAsync(1);
        await observer.SendAsync(new ObserveRequest(null));
        await observer.WaitForAsync<ObserverViewUpdate>(_ => true);

        await observer.SendAsync(Lowering());
        ObserverViewUpdate changed = await observer.WaitForAsync<ObserverViewUpdate>(update => !update.View.Settings.Diplomacy.AiMessages);

        Assert.True(changed.CanChangeOptions);
    }

    /// <summary>Agreements over a lowered allowance close, and every client sees them closed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the handler's case of a change that ends the agreements it no longer allows.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The no-entry-zone agreement ends with the game's reason, and the non-aggression agreement stays active. The player's view lists them in those states.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AgreementsOverALoweredAllowanceClose()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 2, hostSeat: 1, prepare: WithAgreements(AgreementKind.NonAggression, AgreementKind.NoEntryZone));
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(new ChangeOptionsRequest(true, AgreementOptions.Default with { NoEntryZone = AgreementAllowance.Off }));
        SeatViewUpdate view = await host.WaitForViewAsync(update => update.View.Diplomacy.Agreements.Any(row => row.State == AgreementState.Ended));

        Assert.Equal([AgreementStatus.Active, AgreementStatus.Ended], harness.Match.State.Diplomacy.Agreements.OrderBy(row => row.Id).Select(row => row.Status));
        Assert.Equal([AgreementState.Active, AgreementState.Ended], view.View.Diplomacy.Agreements.Select(row => row.State));
    }

    /// <summary>A request with no set of allowances, or an allowance that no name stands for, is refused.</summary>
    /// <remarks>
    /// <para>Purpose: A process can send what a socket never carries.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Both are refused as invalid options, and the options are as before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AMissingOrUnknownValueIsRefusedAsInvalidOptions()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(new ChangeOptionsRequest(false, null!));
        RequestRejected missing = await host.WaitForAsync<RequestRejected>(_ => true);
        await host.SendAsync(new ChangeOptionsRequest(false, AgreementOptions.Default with { JointAction = (AgreementAllowance)42 }));
        RequestRejected unknown = await host.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.InvalidOptions, missing.Reason);
        Assert.Equal(RejectionReason.InvalidOptions, unknown.Reason);
        Assert.True(harness.Match.State.Settings.Diplomacy.AiMessages);
    }

    /// <summary>AI messages turned off while a talk is out store nothing between AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: The results of a round are stored by the options in force when they arrive, so a message from one AI to another that was written under the old options is not kept, while a message to a human is.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The human reads the line addressed to it, and no message from seat 2 to seat 3 is in the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AiMessagesTurnedOffDuringARoundStoreNothingBetweenAiSeats()
    {
        MatchState? state = null;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int held = 0;
        var calls = new FakeModelCalls(async (_, request, token) =>
        {
            if (!IsTalk(request))
            {
                return FakeModelCalls.Text(Orders);
            }

            if (SeatOf(state!, request) != 2)
            {
                return FakeModelCalls.Text("""{"messages":[],"stances":[]}""");
            }

            Interlocked.Increment(ref held);
            await gate.Task.WaitAsync(token);
            string toThree = state!.Seats[2].Code.ToString();
            string toOne = state.Seats[0].Code.ToString();
            return FakeModelCalls.Text($$"""{"messages":[{"to":"{{toThree}}","text":"Between AIs."},{"to":"{{toOne}}","text":"To the human."}],"stances":[]}""");
        });
        await using var harness = new ModelSessionHarness(maps.Map, "HAA", calls, new ModelSessionSetup { Prepare = opening => state = opening, Messages = true, HostSeat = 1 });
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => Volatile.Read(ref held) == 1);

        await host.SendAsync(new ChangeOptionsRequest(false, AgreementOptions.Default));
        await host.WaitForViewAsync(update => !update.View.Settings.Diplomacy.AiMessages);
        gate.SetResult();
        MessagesUpdate arrived = await host.WaitForAsync<MessagesUpdate>(update => update.Messages.Any(line => line.Text == "To the human."));

        Assert.Equal(1, harness.Match.State.TurnNumber);
        Assert.Contains(arrived.Messages, line => line.To == new SeatId(1));
        Assert.DoesNotContain(harness.Match.State.Diplomacy.Messages, message => message.Text == "Between AIs.");
    }

    /// <summary>A decision on an agreement is dropped when AI messages went off while the consultation was out.</summary>
    /// <remarks>
    /// <para>Purpose: The reply comes back to a match where agreements are no longer in play. As a control, the same reply breaks the agreement when nothing changed.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Without a change the agreement is broken by its commander. With AI messages off in between, it is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="change">Whether the host turns AI messages off while the orders call is out.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ADecisionIsDroppedWhenTheOptionWentOffDuringTheConsultation(bool change)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int held = 0;
        var calls = new FakeModelCalls(async (_, request, token) =>
        {
            if (IsTalk(request))
            {
                return FakeModelCalls.Text("""{"messages":[],"stances":[]}""");
            }

            Interlocked.Increment(ref held);
            await gate.Task.WaitAsync(token);
            return FakeModelCalls.Text(BreakingOrders);
        });
        await using var harness = new ModelSessionHarness(maps.Map, "HAA", calls, new ModelSessionSetup { Messages = true, HostSeat = 1, Prepare = WithAgreements(AgreementKind.NonAggression) });
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        await harness.WaitUntilAsync(() => Volatile.Read(ref held) == 2);

        if (change)
        {
            await host.SendAsync(new ChangeOptionsRequest(false, AgreementOptions.Default));
            await host.WaitForViewAsync(update => !update.View.Settings.Diplomacy.AiMessages);
        }

        gate.SetResult();
        await host.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await host.WaitForViewAsync(update => update.View.TurnNumber == 2);

        SideAgreement row = Assert.Single(harness.Match.State.Diplomacy.Agreements);
        Assert.Equal(change, row.Status != AgreementStatus.BrokenByMe && row.Decision is null);
    }
}
