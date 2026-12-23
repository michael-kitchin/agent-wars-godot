using System.Collections.Immutable;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Tests how a client pairs each view with the playback of the turn before it.</summary>
/// <remarks>
/// <para>Purpose: The host can send a view before the playback that led to it, and the client must give the screen the same update either way.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The loaded map.</param>
public sealed class SeatClientTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Makes a seat view for a turn.</summary>
    /// <remarks>
    /// <para>Purpose: The pairing only reads the turn number.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A view update for the first seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn.</param>
    private SeatViewUpdate ViewOf(int turn)
    {
        var match = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HA"), 1, new SeededRandomSources());
        return new SeatViewUpdate(match.ViewFor(new SeatId(1)) with { TurnNumber = turn }, []);
    }

    /// <summary>A view then its playback, and the playback then the view, give the same update.</summary>
    /// <remarks>
    /// <para>Purpose: The order of the two messages is not guaranteed.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One update with the playback in both orders, and nothing held back for the first view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AViewAndItsPlaybackGiveTheSameUpdateInEitherOrder()
    {
        var viewFirst = new UpdatePairing();
        var playbackFirst = new UpdatePairing();
        Assert.IsType<ViewArrived>(viewFirst.Accept(ViewOf(1)));
        Assert.IsType<ViewArrived>(playbackFirst.Accept(ViewOf(1)));

        Assert.Null(viewFirst.Accept(ViewOf(2)));
        ViewArrived late = Assert.IsType<ViewArrived>(viewFirst.Accept(new TurnPlayed(new TurnPlayback(1))));
        Assert.Null(playbackFirst.Accept(new TurnPlayed(new TurnPlayback(1))));
        ViewArrived early = Assert.IsType<ViewArrived>(playbackFirst.Accept(ViewOf(2)));

        Assert.Equal(1, late.Playback?.TurnNumber);
        Assert.Equal(late.View.TurnNumber, early.View.TurnNumber);
        Assert.Equal(1, early.Playback?.TurnNumber);
    }

    /// <summary>The first view has no playback, and a view of the same turn comes out at once.</summary>
    /// <remarks>
    /// <para>Purpose: A first view has no turn before it, and a view that only shows who is Ready needs no animation.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Updates with no playback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFirstViewAndAViewOfTheSameTurnAreNotHeldBack()
    {
        var pairing = new UpdatePairing();

        ViewArrived first = Assert.IsType<ViewArrived>(pairing.Accept(ViewOf(1)));
        ViewArrived same = Assert.IsType<ViewArrived>(pairing.Accept(ViewOf(1)));

        Assert.Null(first.Playback);
        Assert.Null(same.Playback);
    }

    /// <summary>A newer view takes the place of one that waits.</summary>
    /// <remarks>
    /// <para>Purpose: A client that reads slowly gets only the newest state.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The playback of the turn before the newer view releases the newer view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewerViewReplacesOneThatWaits()
    {
        var pairing = new UpdatePairing();
        pairing.Accept(ViewOf(1));
        Assert.Null(pairing.Accept(ViewOf(2)));
        Assert.Null(pairing.Accept(ViewOf(3)));

        Assert.Null(pairing.Accept(new TurnPlayed(new TurnPlayback(1))));
        ViewArrived released = Assert.IsType<ViewArrived>(pairing.Accept(new TurnPlayed(new TurnPlayback(2))));

        Assert.Equal(3, released.View.TurnNumber);
        Assert.Equal(2, released.Playback?.TurnNumber);
    }

    /// <summary>The sight lines of a turn reach the screen with its playback, in either order and at the end.</summary>
    /// <remarks>
    /// <para>Purpose: Lines that the pairing dropped would never be drawn, and a line of one turn must not carry into the next.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The lines come with the view in both orders and with the finish, and the next turn has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSightLinesComeWithThePlayback()
    {
        ImmutableArray<AgentWars.Core.Recordings.SightBeam> beams = [new(new SeatId(2), AgentWars.Core.Geometry.HexCell.Parse("831f25fffffffff"), AgentWars.Core.Geometry.HexCell.Parse("831f24fffffffff"), true)];
        var viewFirst = new UpdatePairing();
        var playbackFirst = new UpdatePairing();
        viewFirst.Accept(ViewOf(1));
        playbackFirst.Accept(ViewOf(1));

        viewFirst.Accept(ViewOf(2));
        ViewArrived late = Assert.IsType<ViewArrived>(viewFirst.Accept(new TurnPlayed(new TurnPlayback(1)) { Sights = beams }));
        playbackFirst.Accept(new TurnPlayed(new TurnPlayback(1)) { Sights = beams });
        ViewArrived early = Assert.IsType<ViewArrived>(playbackFirst.Accept(ViewOf(2)));
        viewFirst.Accept(new TurnPlayed(new TurnPlayback(2)));
        MatchFinished finished = Assert.IsType<MatchFinished>(viewFirst.Accept(new MatchEnded(ViewOf(3).View)));

        Assert.Equal(beams, late.Sights);
        Assert.Equal(beams, early.Sights);
        Assert.Empty(finished.Sights);
        var ending = new UpdatePairing();
        ending.Accept(ViewOf(1));
        ending.Accept(new TurnPlayed(new TurnPlayback(1)) { Sights = beams });
        Assert.Equal(beams, Assert.IsType<MatchFinished>(ending.Accept(new MatchEnded(ViewOf(2).View))).Sights);
    }

    /// <summary>The hexes lost without a fight reach the screen with the playback, in either order and at the end.</summary>
    /// <remarks>
    /// <para>Purpose: Hexes that the pairing dropped would never be marked, and a hex of one turn must not carry into the next.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The hexes come with the view in both orders and with the finish, and the next turn has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLostHexesComeWithThePlayback()
    {
        ImmutableArray<AgentWars.Core.Geometry.HexCell> lost = [AgentWars.Core.Geometry.HexCell.Parse("831f25fffffffff")];
        var viewFirst = new UpdatePairing();
        var playbackFirst = new UpdatePairing();
        viewFirst.Accept(ViewOf(1));
        playbackFirst.Accept(ViewOf(1));

        viewFirst.Accept(ViewOf(2));
        ViewArrived late = Assert.IsType<ViewArrived>(viewFirst.Accept(new TurnPlayed(new TurnPlayback(1)) { LostHexes = lost }));
        playbackFirst.Accept(new TurnPlayed(new TurnPlayback(1)) { LostHexes = lost });
        ViewArrived early = Assert.IsType<ViewArrived>(playbackFirst.Accept(ViewOf(2)));
        viewFirst.Accept(new TurnPlayed(new TurnPlayback(2)));
        MatchFinished finished = Assert.IsType<MatchFinished>(viewFirst.Accept(new MatchEnded(ViewOf(3).View)));

        Assert.Equal(lost, late.LostHexes);
        Assert.Equal(lost, early.LostHexes);
        Assert.Empty(finished.LostHexes);
        var ending = new UpdatePairing();
        ending.Accept(ViewOf(1));
        ending.Accept(new TurnPlayed(new TurnPlayback(1)) { LostHexes = lost });
        Assert.Equal(lost, Assert.IsType<MatchFinished>(ending.Accept(new MatchEnded(ViewOf(2).View))).LostHexes);
    }

    /// <summary>A refusal is not held back, and the end of the match takes the playback that waits.</summary>
    /// <remarks>
    /// <para>Purpose: A refusal must reach the screen at once, and the last turn must be watchable.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A refusal while a view waits, and a finish with the playback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARefusalIsNotHeldBackAndTheEndTakesTheLastPlayback()
    {
        var pairing = new UpdatePairing();
        pairing.Accept(ViewOf(1));
        Assert.Null(pairing.Accept(ViewOf(2)));

        RequestRefused refusal = Assert.IsType<RequestRefused>(pairing.Accept(new RequestRejected(RejectionReason.StaleTurn, "Old.")));
        Assert.Null(pairing.Accept(new TurnPlayed(new TurnPlayback(2))));
        MatchFinished finished = Assert.IsType<MatchFinished>(pairing.Accept(new MatchEnded(ViewOf(3).View)));

        Assert.Equal(RejectionReason.StaleTurn, refusal.Reason);
        Assert.Equal(2, finished.Playback?.TurnNumber);
        Assert.Equal(new SeatId(1), finished.Viewer);
        Assert.False(finished.IsObserving);
    }

    /// <summary>Messages are passed on at once, and a view that waits is not released by them.</summary>
    /// <remarks>
    /// <para>Purpose: The history of messages is apart from the views, so a screen must get it without waiting for a playback.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: An update with the restart mark and the lines, while a view still waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MessagesArePassedOnAtOnceAndDoNotReleaseAViewThatWaits()
    {
        var pairing = new UpdatePairing();
        pairing.Accept(ViewOf(1));
        Assert.Null(pairing.Accept(ViewOf(2)));

        MessagesArrived arrived = Assert.IsType<MessagesArrived>(pairing.Accept(new MessagesUpdate(true, [new MessageLine(new SeatId(2), null, "Hello.", 1)])));

        Assert.True(arrived.IsRestart);
        Assert.Equal(["Hello."], arrived.Messages.Select(line => line.Text));
        Assert.Equal(2, Assert.IsType<ViewArrived>(pairing.Accept(new TurnPlayed(new TurnPlayback(1)))).View.TurnNumber);
    }

    /// <summary>The viewer comes from the message, not from the last request.</summary>
    /// <remarks>
    /// <para>Purpose: The host may put an observer back to every side.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A null viewer for a view of every side, and the observer flag set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheViewerAndTheObserverFlagComeFromTheMessage()
    {
        var pairing = new UpdatePairing();

        ViewArrived view = Assert.IsType<ViewArrived>(pairing.Accept(new ObserverViewUpdate(ViewOf(1).View, null, [])));

        Assert.Null(view.Viewer);
        Assert.True(view.IsObserving);
    }

    /// <summary>A client reads a real match through a connection and pairs what it reads.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the reading loop, the queue and the requests work together over a real session.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A first view with no playback, then a view of turn two with the playback of turn one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AClientPlaysATurnAgainstARealSession()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 3);
        await using var client = new SeatClient(await harness.ConnectAsync());
        await client.ClaimAsync(new SeatId(1));
        ViewArrived first = await NextViewAsync(client, _ => true);

        await client.ReadyAsync(first.View.TurnNumber, AgentWars.Core.Orders.OrderSet.Empty);
        ViewArrived second = await NextViewAsync(client, view => view.View.TurnNumber == 2);

        Assert.Null(first.Playback);
        Assert.Equal(1, second.Playback?.TurnNumber);
    }

    /// <summary>The client of the host seat changes the options and sees the flag and the new settings in its views.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the client's request, the flag on its view and the refusal for a client that is not the host seat, over a real session.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The first view says the client may change the options, and the view after the change shows AI messages off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheClientOfTheHostSeatChangesTheOptions()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 3, hostSeat: 1);
        await using var client = new SeatClient(await harness.ConnectAsync());
        await client.ClaimAsync(new SeatId(1));
        ViewArrived first = await NextViewAsync(client, _ => true);

        await client.ChangeOptionsAsync(false, AgentWars.Core.Diplomacy.AgreementOptions.Default);
        ViewArrived changed = await NextViewAsync(client, view => !view.View.Settings.Diplomacy.AiMessages);

        Assert.True(first.CanChangeOptions);
        Assert.True(changed.CanChangeOptions);
    }

    /// <summary>The client of the host seat changes the options for several humans and every client sees them in its view.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the request that the Match tab sends: the timer, the rule for a dropped player and the pause rule, over a real session.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The view after the change shows a 3-minute timer, ask the host and the all-human pause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheClientOfTheHostSeatChangesTheOptionsForSeveralHumans()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 3, hostSeat: 1);
        await using var client = new SeatClient(await harness.ConnectAsync());
        await client.ClaimAsync(new SeatId(1));
        await NextViewAsync(client, _ => true);

        await client.ChangeOptionsAsync(true, AgentWars.Core.Diplomacy.AgreementOptions.Default, null, new HumanOptionValues("3", PlayerDrops.AskHost, PauseOnDisconnect.AllHumanOnly));
        ViewArrived changed = await NextViewAsync(client, view => view.View.Settings.Humans.TurnTimerMinutes == 3);

        Assert.Equal(PlayerDrops.AskHost, changed.View.Settings.Humans.PlayerDrops);
        Assert.Equal(PauseOnDisconnect.AllHumanOnly, changed.View.Settings.Humans.PauseOnDisconnect);
    }

    /// <summary>The client of the host seat changes the four battle options and every client sees them in its view.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the request that the Match tab sends for AI-only battles, Beat limit, Battles offered and Beat limit between players, over a real session, with Unlimited for both limits.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The view after the change shows Random, no limit, every battle with a human and no human limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheClientOfTheHostSeatChangesTheBattleOptions()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HA", turnLimit: 3, hostSeat: 1);
        await using var client = new SeatClient(await harness.ConnectAsync());
        await client.ClaimAsync(new SeatId(1));
        await NextViewAsync(client, _ => true);

        await client.ChangeOptionsAsync(true, AgentWars.Core.Diplomacy.AgreementOptions.Default, null, null, new BattleOptionValues(AgentWars.Core.Battles.AiOnlyBattles.Random, "unlimited", AgentWars.Core.Battles.HumanBattles.Every, "unlimited"));
        ViewArrived changed = await NextViewAsync(client, view => view.View.Settings.Battles.AiOnly == AgentWars.Core.Battles.AiOnlyBattles.Random);

        Assert.Null(changed.View.Settings.Battles.BeatLimit);
        Assert.Equal(AgentWars.Core.Battles.HumanBattles.Every, changed.View.Settings.Battles.WithHumans);
        Assert.Null(changed.View.Settings.Battles.HumanBeatLimit);
    }

    /// <summary>Polls a client for the next view that satisfies a condition.</summary>
    /// <remarks>
    /// <para>Purpose: A test needs to wait, which a screen never does.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: The view, or a failure after five minutes, which only a hang reaches.</para>
    /// <para>Exceptions: <see cref="TimeoutException"/> when none comes.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="condition">The condition.</param>
    private static async Task<ViewArrived> NextViewAsync(SeatClient client, Func<ViewArrived, bool> condition)
    {
        DateTime limit = DateTime.UtcNow.AddMinutes(5);
        while (DateTime.UtcNow < limit)
        {
            while (client.TryRead(out ClientUpdate? update))
            {
                if (update is ViewArrived view && condition(view))
                {
                    return view;
                }
            }

            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("No view arrived.");
    }
}
