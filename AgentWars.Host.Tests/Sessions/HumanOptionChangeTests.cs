using AgentWars.Core.Diplomacy;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Tests that the host seat changes the options of several humans during a match.</summary>
/// <remarks>
/// <para>Purpose: Proves which options may change, who may change them, that a value that is not offered is refused, and that what a knocked-out player sees stays as it was.</para>
/// <para>When to use: Run it after a change to <c>HumanOptionChange</c> or <c>OptionRequests</c>.</para>
/// <para>Expected outcome: Each test passes. Each asserts one outcome.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HumanOptionChangeTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Makes a request that changes only the options of several humans.</summary>
    private static ChangeOptionsRequest Change(string? timer = null, PlayerDrops? drops = null, PauseOnDisconnect? pause = null, string? beats = null) =>
        new(true, AgreementOptions.Default) { TurnTimer = timer, PlayerDrops = drops, PauseOnDisconnect = pause, HumanBeatLimit = beats };

    /// <summary>The host seat sets a turn timer.</summary>
    [Fact]
    public async Task TheHostSeatSetsTheTurnTimer()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Change(timer: "5"));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Humans.TurnTimerMinutes == 5);

        Assert.Equal(5, harness.Match.State.Settings.Humans.TurnTimerMinutes);
    }

    /// <summary>The host seat turns the timer off again.</summary>
    [Fact]
    public async Task TheHostSeatTurnsTheTurnTimerOff()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        await host.SendAsync(Change(timer: "5"));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Humans.TurnTimerMinutes == 5);

        await host.SendAsync(Change(timer: "off"));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Humans.TurnTimerMinutes is null);

        Assert.Null(harness.Match.State.Settings.Humans.TurnTimerMinutes);
    }

    /// <summary>The host seat changes what a drop does.</summary>
    [Fact]
    public async Task TheHostSeatChangesWhatADropDoes()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Change(drops: PlayerDrops.AskHost));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Humans.PlayerDrops == PlayerDrops.AskHost);

        Assert.Equal(PlayerDrops.AskHost, harness.Match.State.Settings.Humans.PlayerDrops);
    }

    /// <summary>The host seat changes the pause option.</summary>
    [Fact]
    public async Task TheHostSeatChangesThePauseOption()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Change(pause: PauseOnDisconnect.AllHumanOnly));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Humans.PauseOnDisconnect == PauseOnDisconnect.AllHumanOnly);

        Assert.Equal(PauseOnDisconnect.AllHumanOnly, harness.Match.State.Settings.Humans.PauseOnDisconnect);
    }

    /// <summary>The host seat changes the beat limit between humans.</summary>
    [Fact]
    public async Task TheHostSeatChangesTheBeatLimitBetweenHumans()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Change(beats: "20"));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Battles.HumanBeatLimit == 20);

        Assert.Equal(20, harness.Match.State.Settings.Battles.HumanBeatLimit);
    }

    /// <summary>The host seat lifts the beat limit between humans.</summary>
    [Fact]
    public async Task TheHostSeatLiftsTheBeatLimitBetweenHumans()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Change(beats: "unlimited"));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Battles.HumanBeatLimit is null);

        Assert.Null(harness.Match.State.Settings.Battles.HumanBeatLimit);
    }

    /// <summary>A change of the AI-only beat limit leaves the limit between humans as it was.</summary>
    [Fact]
    public async Task ChangingTheAiOnlyLimitLeavesTheLimitBetweenHumansAlone()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        await host.SendAsync(Change(beats: "20"));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Battles.HumanBeatLimit == 20);

        await host.SendAsync(new ChangeOptionsRequest(true, AgreementOptions.Default, null, "unlimited"));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Battles.BeatLimit is null);

        Assert.Equal(20, harness.Match.State.Settings.Battles.HumanBeatLimit);
    }

    /// <summary>A request that gives no value changes none of the options of several humans.</summary>
    [Fact]
    public async Task ARequestWithNoValueLeavesTheOptionsAlone()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);
        await host.SendAsync(Change(timer: "10", drops: PlayerDrops.AskHost));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Humans.TurnTimerMinutes == 10);

        await host.SendAsync(new ChangeOptionsRequest(false, AgreementOptions.Default));
        await harness.WaitUntilAsync(() => !harness.Match.State.Settings.Diplomacy.AiMessages);

        Assert.Equal((10, PlayerDrops.AskHost), (harness.Match.State.Settings.Humans.TurnTimerMinutes, harness.Match.State.Settings.Humans.PlayerDrops));
    }

    /// <summary>What a knocked-out player sees stays as it was at the start.</summary>
    [Fact]
    public async Task WhatAKnockedOutPlayerSeesStaysAsItWas()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Change(timer: "5"));
        await harness.WaitUntilAsync(() => harness.Match.State.Settings.Humans.TurnTimerMinutes == 5);

        Assert.Equal(KnockedOutSee.OwnView, harness.Match.State.Settings.Humans.KnockedOutSee);
    }

    /// <summary>A seat that is not the host seat is refused.</summary>
    [Fact]
    public async Task AnotherSeatIsRefused()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);

        await other.SendAsync(Change(timer: "5"));
        RequestRejected refused = await other.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.NotHostSeat, refused.Reason);
    }

    /// <summary>A refused request from another seat changes nothing.</summary>
    [Fact]
    public async Task AnotherSeatChangesNothing()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient other = await harness.ConnectSeatedClientAsync(2);
        await other.SendAsync(Change(timer: "5"));
        await other.WaitForAsync<RequestRejected>(_ => true);

        Assert.Null(harness.Match.State.Settings.Humans.TurnTimerMinutes);
    }

    /// <summary>A timer that is not offered is refused as invalid options.</summary>
    [Theory]
    [InlineData("7")]
    [InlineData("05")]
    [InlineData("+5")]
    [InlineData("soon")]
    [InlineData("")]
    public async Task ATimerThatIsNotOfferedIsRefused(string timer)
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Change(timer: timer));
        RequestRejected refused = await host.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.InvalidOptions, refused.Reason);
    }

    /// <summary>A beat limit between humans that is not offered is refused.</summary>
    [Theory]
    [InlineData("35")]
    [InlineData("050")]
    [InlineData("many")]
    public async Task ABeatLimitThatIsNotOfferedIsRefused(string beats)
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Change(beats: beats));
        RequestRejected refused = await host.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.InvalidOptions, refused.Reason);
    }

    /// <summary>A drop option that is not known is refused.</summary>
    [Fact]
    public async Task ADropOptionThatIsNotKnownIsRefused()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Change(drops: (PlayerDrops)9));
        RequestRejected refused = await host.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.InvalidOptions, refused.Reason);
    }

    /// <summary>A refused value changes none of the other values that came with it.</summary>
    [Fact]
    public async Task ARefusedRequestChangesNothingElse()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HHA", turnLimit: 2, hostSeat: 1);
        TestClient host = await harness.ConnectSeatedClientAsync(1);

        await host.SendAsync(Change(timer: "5", beats: "35"));
        await host.WaitForAsync<RequestRejected>(_ => true);

        Assert.Null(harness.Match.State.Settings.Humans.TurnTimerMinutes);
    }
}
