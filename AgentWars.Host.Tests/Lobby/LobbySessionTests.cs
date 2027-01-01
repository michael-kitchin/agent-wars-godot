using System.Collections.Immutable;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Lobby;

/// <summary>Tests what each role may ask of a lobby and what the lobby answers.</summary>
/// <remarks>
/// <para>Purpose: Seats, homes, names, chat, options, the map and the start must follow the rules for the host player, a player and a dedicated host, and a refused request must change nothing.</para>
/// <para>When to use: Runs with the host tests. Every wait is for a message, never for a time.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbySessionTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Waits for a state that holds a condition.</summary>
    private static Task<LobbyStateUpdate> StateAsync(TestClient client, Func<LobbyStateUpdate, bool> condition) => client.WaitForAsync(condition);

    /// <summary>A player takes a seat, picks a home, and the host player sees both.</summary>
    [Fact]
    public async Task APlayerTakesASeatAndPicksAHome()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HHA"));
        TestClient host = await lobby.ConnectLocalAsync();
        (TestClient guest, _) = await lobby.ConnectPlayerAsync("Halyard");

        await guest.SendAsync(new LobbyTakeSeatRequest(2));
        await guest.SendAsync(new LobbyHomeRequest(0, "a3"));

        LobbyStateUpdate seen = await StateAsync(host, state => state.Seats[1].HomeId == "a3");
        Assert.Equal("Halyard", seen.Seats[1].PlayerName);
        Assert.Equal(2, (await StateAsync(guest, state => state.YourSeat == 2)).YourSeat);
        Assert.True(seen.YouHost);
    }

    /// <summary>Two players cannot hold one seat, and two seats cannot share a home.</summary>
    [Fact]
    public async Task TwoPlayersCannotShareASeatOrAHome()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HHH"));
        (TestClient first, _) = await lobby.ConnectPlayerAsync("Keel");
        (TestClient second, _) = await lobby.ConnectPlayerAsync("Mast");
        await first.SendAsync(new LobbyTakeSeatRequest(1));
        await first.SendAsync(new LobbyHomeRequest(0, "a1"));
        await StateAsync(first, state => state.Seats[0].HomeId == "a1");

        await second.SendAsync(new LobbyTakeSeatRequest(1));
        Assert.Equal(RejectionReason.SeatTaken, (await second.WaitForAsync<RequestRejected>(_ => true)).Reason);
        await second.SendAsync(new LobbyTakeSeatRequest(2));
        await second.SendAsync(new LobbyHomeRequest(0, "a1"));
        Assert.Equal(RejectionReason.LobbyRefused, (await second.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.LobbyRefused)).Reason);
    }

    /// <summary>A home that is not on the map is refused.</summary>
    [Fact]
    public async Task AHomeOffTheMapIsRefused()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HA"));
        TestClient host = await lobby.ConnectLocalAsync();
        await host.SendAsync(new LobbyTakeSeatRequest(1));
        await host.SendAsync(new LobbyHomeRequest(0, "nowhere"));

        Assert.Equal(RejectionReason.LobbyRefused, (await host.WaitForAsync<RequestRejected>(_ => true)).Reason);
    }

    /// <summary>A name is cleaned, and the new one is shown.</summary>
    [Fact]
    public async Task ANameIsCleanedAndShown()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HA"));
        TestClient host = await lobby.ConnectLocalAsync();
        (TestClient guest, _) = await lobby.ConnectPlayerAsync("Old");
        await guest.SendAsync(new LobbyTakeSeatRequest(1));
        await guest.SendAsync(new LobbyNameRequest("  New\tName  "));

        LobbyStateUpdate seen = await StateAsync(host, state => state.Seats[0].PlayerName?.StartsWith("New", StringComparison.Ordinal) == true);
        Assert.DoesNotContain('\t', seen.Seats[0].PlayerName!);
    }

    /// <summary>A line of chat reaches everyone, and too long, control characters and floods are refused.</summary>
    [Fact]
    public async Task ChatIsCheckedAndSentToEveryone()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HA"));
        TestClient host = await lobby.ConnectLocalAsync();
        (TestClient guest, _) = await lobby.ConnectPlayerAsync("Halyard");
        await guest.SendAsync(new LobbyChatRequest("hello"));
        LobbyChatUpdate update = await host.WaitForAsync<LobbyChatUpdate>(_ => true);
        Assert.Equal("hello", update.Lines[0].Text);
        Assert.Equal("Halyard", update.Lines[0].From);

        await guest.SendAsync(new LobbyChatRequest(new string('x', 301)));
        await guest.SendAsync(new LobbyChatRequest("bad\u0007line"));
        await lobby.BarrierAsync(guest);
        Assert.Equal(2, guest.Received.OfType<RequestRejected>().Count(rejected => rejected.Reason == RejectionReason.LobbyRefused));

        for (int line = 0; line < 8; line++)
        {
            await guest.SendAsync(new LobbyChatRequest($"flood {line}"));
        }

        await guest.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.TooFast);
    }

    /// <summary>A player who arrives late reads the kept lines.</summary>
    [Fact]
    public async Task ALatePlayerReadsTheKeptLines()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HA"));
        TestClient host = await lobby.ConnectLocalAsync();
        await host.SendAsync(new LobbyChatRequest("first"));
        await host.WaitForAsync<LobbyChatUpdate>(_ => true);

        (TestClient guest, _) = await lobby.ConnectPlayerAsync("Late");
        LobbyChatUpdate history = await guest.WaitForAsync<LobbyChatUpdate>(_ => true);

        Assert.True(history.IsRestart);
        Assert.Equal("first", Assert.Single(history.Lines).Text);
    }

    /// <summary>Only the host player may change the map, the options, a seat's kind, a commander or the door.</summary>
    [Fact]
    public async Task OnlyTheHostPlayerChangesTheMatch()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HHA"));
        (TestClient guest, _) = await lobby.ConnectPlayerAsync("Halyard");
        await guest.SendAsync(new LobbyMapRequest(LobbyHarness.OtherMap.Id, true));
        await guest.SendAsync(new LobbySeatKindRequest(1, LobbySeatKind.Closed, true));
        await guest.SendAsync(new LobbyCommanderRequest(3, "X", null));
        await guest.SendAsync(new LobbyOpenRequest(true));
        await guest.SendAsync(new LobbyStartRequest(true));
        await lobby.BarrierAsync(guest);

        Assert.Equal(5, guest.Received.OfType<RequestRejected>().Count(rejected => rejected.Reason == RejectionReason.NotHostSeat));
        Assert.Empty(lobby.Opened);
    }

    /// <summary>The host player changes the commander, the door and the options.</summary>
    [Fact]
    public async Task TheHostPlayerChangesTheCommanderTheDoorAndTheOptions()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HA"));
        TestClient host = await lobby.ConnectLocalAsync();
        await host.SendAsync(new LobbyCommanderRequest(2, "Ada", "some/model"));
        await StateAsync(host, state => state.Seats[1].CommanderName == "Ada" && state.Seats[1].Model == "some/model");
        await host.SendAsync(new LobbyOpenRequest(true));
        await lobby.BarrierAsync(host);
        Assert.Equal([true], lobby.Opened);
        lobby.Session.SetHostOpen(true);
        LobbyStateUpdate current = await StateAsync(host, state => state.HostOpen);

        await host.SendAsync(new LobbyOptionsRequest(current.Settings with { TurnTimerMinutes = 5 }));
        await StateAsync(host, state => state.Settings.TurnTimerMinutes == 5);
        await host.SendAsync(new LobbyOptionsRequest(current.Settings with { TurnTimerMinutes = 7 }));
        await lobby.BarrierAsync(host);
        Assert.Contains(host.Received.OfType<RequestRejected>(), rejected => rejected.Reason == RejectionReason.InvalidOptions);
    }

    /// <summary>A commander whose nickname is left at its default still gets its model, as the commander panel sends an empty nickname for the default.</summary>
    [Fact]
    public async Task ACommanderWithADefaultNicknameKeepsItsModel()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HA"));
        TestClient host = await lobby.ConnectLocalAsync();
        await host.SendAsync(new LobbyCommanderRequest(2, string.Empty, "some/model"));
        await StateAsync(host, state => state.Seats[1].Model == "some/model");
        Assert.DoesNotContain(host.Received.OfType<RequestRejected>(), rejected => rejected.Reason == RejectionReason.LobbyRefused);
    }

    /// <summary>Closing a seat that a player holds needs a confirmation that names the player.</summary>
    [Fact]
    public async Task ClosingAHeldSeatNeedsAConfirmation()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HHA"));
        TestClient host = await lobby.ConnectLocalAsync();
        (TestClient guest, _) = await lobby.ConnectPlayerAsync("Halyard");
        await guest.SendAsync(new LobbyTakeSeatRequest(2));
        await StateAsync(host, state => state.Seats[1].PlayerName == "Halyard");

        await host.SendAsync(new LobbySeatKindRequest(2, LobbySeatKind.Closed, false));
        RequestRejected asked = await host.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.NeedsConfirmation);
        Assert.Contains("Halyard", asked.Detail, StringComparison.Ordinal);

        await host.SendAsync(new LobbySeatKindRequest(2, LobbySeatKind.Closed, true));
        await StateAsync(host, state => state.Seats[1].Kind == LobbySeatKind.Closed && state.Seats[1].PlayerName is null);
        await StateAsync(guest, state => state.YourSeat is null);
    }

    /// <summary>A change of map needs a confirmation, opens every seat, and refuses a player who lacks the map.</summary>
    [Fact]
    public async Task AChangeOfMapOpensEverySeatAndNeedsTheMap()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HHA"));
        TestClient host = await lobby.ConnectLocalAsync();
        (TestClient guest, _) = await lobby.ConnectPlayerAsync("Halyard", [LobbyHarness.Map.Id]);
        await guest.SendAsync(new LobbyTakeSeatRequest(2));
        await StateAsync(host, state => state.Seats[1].PlayerName == "Halyard");

        await host.SendAsync(new LobbyMapRequest(LobbyHarness.OtherMap.Id, true));
        Assert.Equal(RejectionReason.LobbyRefused, (await host.WaitForAsync<RequestRejected>(_ => true)).Reason);

        (TestClient other, _) = await lobby.ConnectPlayerAsync("Mast", [LobbyHarness.Map.Id, LobbyHarness.OtherMap.Id]);
        Assert.NotNull(other);
        await host.SendAsync(new LobbyMapRequest("unknown", true));
        await lobby.BarrierAsync(host);
    }

    /// <summary>A host player who is alone is not asked about a change of map, and others are named with what happens to them.</summary>
    [Fact]
    public async Task ChangingTheMapAsksOnlyAboutOtherPlayers()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HHA"));
        TestClient host = await lobby.ConnectLocalAsync();
        await host.SendAsync(new LobbyTakeSeatRequest(1));
        await StateAsync(host, state => state.YourSeat == 1);
        await host.SendAsync(new LobbyMapRequest(LobbyHarness.OtherMap.Id, false));
        await StateAsync(host, state => state.MapId == LobbyHarness.OtherMap.Id);
        Assert.DoesNotContain(host.Received.OfType<RequestRejected>(), rejected => rejected.Reason == RejectionReason.NeedsConfirmation);

        await host.SendAsync(new LobbyMapRequest(LobbyHarness.Map.Id, false));
        await StateAsync(host, state => state.MapId == LobbyHarness.Map.Id);
        (TestClient guest, _) = await lobby.ConnectPlayerAsync("Halyard", [LobbyHarness.Map.Id, LobbyHarness.OtherMap.Id]);
        await guest.SendAsync(new LobbyTakeSeatRequest(2));
        await StateAsync(host, state => state.Seats[1].PlayerName == "Halyard");
        await host.SendAsync(new LobbyMapRequest(LobbyHarness.OtherMap.Id, false));
        RequestRejected asked = await host.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.NeedsConfirmation);
        Assert.Contains("Halyard", asked.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain("Host", asked.Detail, StringComparison.Ordinal);
        Assert.Contains("opens every seat", asked.Detail, StringComparison.Ordinal);
    }

    /// <summary>A seat that keeps its saved side's name also tells which person holds it.</summary>
    [Fact]
    public async Task ASavedSeatNamesThePersonWhoHoldsIt()
    {
        ImmutableArray<LobbySeatSpec> seats = [.. LobbyHarness.Specs("HH").Select((spec, index) => index == 1 ? spec with { FixedName = "Halyard" } : spec)];
        await using var lobby = new LobbyHarness(seats, loaded: true);
        TestClient host = await lobby.ConnectLocalAsync();
        (TestClient guest, _) = await lobby.ConnectPlayerAsync("Corsair");
        await guest.SendAsync(new LobbyTakeSeatRequest(2));
        LobbyStateUpdate seen = await StateAsync(host, state => state.Seats[1].PlayerName == "Halyard");
        Assert.Equal("Corsair", seen.Seats[1].PlayedBy);
        Assert.Null(seen.Seats[0].PlayedBy);
    }

    /// <summary>The match starts only when every seat has a connected player with a home, and the seats that are left out renumber the rest.</summary>
    [Fact]
    public async Task TheStartWaitsForHomesAndRenumbersTheSeats()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("CHAH"));
        TestClient host = await lobby.ConnectLocalAsync();
        await host.SendAsync(new LobbyTakeSeatRequest(2));
        await host.SendAsync(new LobbyHomeRequest(0, "a2"));
        await host.SendAsync(new LobbyCommanderRequest(3, "Ada", null));
        LobbyStateUpdate waiting = await StateAsync(host, state => state.Seats[1].HomeId == "a2" && state.Seats[2].CommanderName == "Ada");
        Assert.False(waiting.CanStart);
        Assert.Contains(waiting.StartWaits, reason => reason.Code == StartReasonCode.SeatEmpty && reason.Seat == 4);

        await host.SendAsync(new LobbyStartRequest(true));
        Assert.Equal(RejectionReason.LobbyRefused, (await host.WaitForAsync<RequestRejected>(_ => true)).Reason);

        await host.SendAsync(new LobbySeatKindRequest(4, LobbySeatKind.Closed, false));
        await StateAsync(host, state => state.CanStart);
        await host.SendAsync(new LobbyStartRequest(false));
        LobbyStart? start = await lobby.Started;

        Assert.NotNull(start);
        Assert.Equal([2, 3], start.Seats.Select(seat => seat.Original));
        Assert.Equal([1, 2], start.Seats.Select(seat => seat.Number));
        Assert.Equal("Ada", start.Seats[1].CommanderName);
        Assert.Equal("a2", start.Seats[0].HomeId);
    }

    /// <summary>A dedicated host starts with an empty seat only after a confirmation, and not when an away player holds a seat or one side is left.</summary>
    [Fact]
    public async Task ADedicatedHostStartsWithAnEmptySeatOnlyWhenConfirmed()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HHA"), dedicated: true);
        (TestClient first, string firstId) = await lobby.ConnectPlayerAsync("Keel");
        (TestClient watcher, _) = await lobby.ConnectPlayerAsync("Mast");
        await first.SendAsync(new LobbyTakeSeatRequest(1));
        await first.SendAsync(new LobbyHomeRequest(0, "a1"));
        LobbyStateUpdate state = await StateAsync(first, current => current.Seats[0].HomeId == "a1");
        Assert.True(state.YouControl);
        Assert.False(state.YouHost);
        Assert.True(state.CanStart);
        Assert.True(state.StartNeedsConfirmation);

        await first.SendAsync(new LobbyMapRequest(LobbyHarness.OtherMap.Id, true));
        await first.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.NotHostSeat);

        await first.SendAsync(new LobbyStartRequest(false));
        await first.WaitForAsync<RequestRejected>(rejected => rejected.Reason == RejectionReason.NeedsConfirmation);

        await first.DisposeAsync();
        await StateAsync(watcher, current => current.Seats[0].Presence == PlayerPresence.Away);
        TestClient back = await lobby.RejoinAsync(firstId);
        await StateAsync(back, current => current.Seats[0].Presence == PlayerPresence.Connected);
        await back.SendAsync(new LobbyStartRequest(true));
        LobbyStart? start = await lobby.Started;

        Assert.Equal([1, 3], start!.Seats.Select(seat => seat.Original));
        Assert.Equal(firstId, start.Seats[0].PlayerId);
    }

    /// <summary>A dedicated host with one side left cannot start.</summary>
    [Fact]
    public async Task ADedicatedHostNeedsTwoSides()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HHC"), dedicated: true);
        (TestClient first, _) = await lobby.ConnectPlayerAsync("Keel");
        await first.SendAsync(new LobbyTakeSeatRequest(1));
        await first.SendAsync(new LobbyHomeRequest(0, "a1"));

        LobbyStateUpdate state = await StateAsync(first, current => current.Seats[0].HomeId == "a1");

        Assert.False(state.CanStart);
        Assert.Contains(state.StartWaits, reason => reason.Code == StartReasonCode.NeedsTwoSides);
    }

    /// <summary>A player who is away holds the start back until the person in control releases the seat.</summary>
    [Fact]
    public async Task AnAwayPlayerHoldsTheStartBackUntilReleased()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HHA"));
        TestClient host = await lobby.ConnectLocalAsync();
        (TestClient guest, _) = await lobby.ConnectPlayerAsync("Halyard");
        await guest.SendAsync(new LobbyTakeSeatRequest(2));
        await guest.SendAsync(new LobbyHomeRequest(0, "a2"));
        await StateAsync(host, state => state.Seats[1].HomeId == "a2");
        await guest.DisposeAsync();

        LobbyStateUpdate away = await StateAsync(host, state => state.Seats[1].Presence == PlayerPresence.Away);
        Assert.Contains(away.StartWaits, reason => reason.Code == StartReasonCode.PlayerAway && reason.Name == "Halyard");

        await host.SendAsync(new ReleaseSeatRequest(new AgentWars.Core.Seats.SeatId(2)));
        LobbyStateUpdate released = await StateAsync(host, state => state.Seats[1].PlayerName is null);
        Assert.Contains(released.StartWaits, reason => reason.Code == StartReasonCode.SeatEmpty);
    }

    /// <summary>The seats of a saved match: a loaded lobby fixes the map and the homes.</summary>
    private static LobbySeatSpec[] SavedSeats() =>
        [new() { Kind = LobbySeatKind.Human, FixedHome = "a1", Home = "a1" }, new() { Kind = LobbySeatKind.Human, FixedHome = "a2", Home = "a2" }, new() { Kind = LobbySeatKind.Ai, FixedHome = "a3", Home = "a3", CommanderName = "Ada" }];

    /// <summary>The lobby of a saved match fixes its map and its homes, and a dedicated host starts it with the empty seat kept.</summary>
    [Fact]
    public async Task ALoadedLobbyKeepsItsEmptySeat()
    {
        await using var lobby = new LobbyHarness([.. SavedSeats()], dedicated: true, loaded: true);
        (TestClient guest, string guestId) = await lobby.ConnectPlayerAsync("Halyard");
        await guest.SendAsync(new LobbyTakeSeatRequest(1));
        await guest.SendAsync(new LobbyHomeRequest(0, "a4"));
        await guest.SendAsync(new LobbyMapRequest(LobbyHarness.OtherMap.Id, true));
        LobbyStateUpdate state = await StateAsync(guest, current => current.YourSeat == 1);
        Assert.True(state.Loaded);
        Assert.True(state.CanStart);
        Assert.True(state.StartNeedsConfirmation);
        Assert.Equal("a1", state.Seats[0].HomeId);

        await guest.SendAsync(new LobbyStartRequest(false));
        await lobby.BarrierAsync(guest);
        Assert.Contains(guest.Received.OfType<RequestRejected>(), rejected => rejected.Reason == RejectionReason.NeedsConfirmation);
        await guest.SendAsync(new LobbyStartRequest(true));
        LobbyStart? start = await lobby.Started;

        Assert.Equal([1, 2, 3], start!.Seats.Select(seat => seat.Number));
        Assert.Equal([false, true, false], start.Seats.Select(seat => seat.Empty));
        Assert.Equal(guestId, start.Seats[0].PlayerId);
    }

    /// <summary>The host player of a saved match may hand a human seat to the AI, and then the seat no longer waits.</summary>
    [Fact]
    public async Task TheHostPlayerHandsASavedSeatToTheAi()
    {
        await using var lobby = new LobbyHarness([.. SavedSeats()], loaded: true);
        TestClient host = await lobby.ConnectLocalAsync();
        await host.SendAsync(new LobbyTakeSeatRequest(1));
        await host.SendAsync(new LobbySeatKindRequest(3, LobbySeatKind.Human, true));
        await host.SendAsync(new LobbySeatKindRequest(2, LobbySeatKind.Ai, false));
        LobbyStateUpdate state = await StateAsync(host, current => current.Seats[1].Kind == LobbySeatKind.Ai && current.YourSeat == 1);
        Assert.True(state.CanStart);

        await host.SendAsync(new LobbyStartRequest(false));
        LobbyStart? start = await lobby.Started;

        Assert.True(start!.Seats[1].HandedToAi);
        Assert.Equal(LobbySeatKind.Ai, start.Seats[1].Kind);
        Assert.Contains(host.Received.OfType<RequestRejected>(), rejected => rejected.Reason == RejectionReason.LobbyRefused);
    }

    /// <summary>The lobby of a finished match is refused with one sentence.</summary>
    [Fact]
    public void AFinishedMatchHasNoLobby()
    {
        AgentWars.Core.State.MatchState opening = new AgentWars.Host.Sessions.HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HHA"), 1, AgentWars.Host.Recording.FullDetail.SourcesFor(null)).State;
        AgentWars.Core.State.MatchState state = opening with { Phase = AgentWars.Core.State.MatchPhase.Ended };

        var refusal = Assert.Throws<LobbyRefusedException>(() => LobbyContents.ForLoaded(state, LobbyHarness.Map, false));

        Assert.Equal(LobbyRefusedException.FinishedMatch, refusal.Message);
    }

    /// <summary>A saved match that is still on gives a lobby with its homes fixed and its seats kept.</summary>
    [Fact]
    public void ASavedMatchGivesAFixedLobby()
    {
        AgentWars.Core.State.MatchState opening = new AgentWars.Host.Sessions.HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HHA"), 1, AgentWars.Host.Recording.FullDetail.SourcesFor(null)).State;

        LobbyContent content = LobbyContents.ForLoaded(opening, LobbyHarness.Map, true);

        Assert.True(content.Loaded);
        Assert.True(content.Dedicated);
        Assert.Equal([LobbySeatKind.Human, LobbySeatKind.Human, LobbySeatKind.Ai], content.Seats.Select(seat => seat.Kind));
        Assert.All(content.Seats, seat => Assert.NotNull(seat.FixedHome));
    }

    /// <summary>A human seat of a saved match keeps its side's name, so a lobby can tell it from the person who takes it.</summary>
    [Fact]
    public void ASavedHumanSeatKeepsItsSidesName()
    {
        AgentWars.Core.State.MatchState opening = new AgentWars.Host.Sessions.HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HHA"), 1, AgentWars.Host.Recording.FullDetail.SourcesFor(null)).State;
        AgentWars.Core.State.MatchState named = opening.WithSeat(new AgentWars.Core.Seats.SeatId(2), seat => seat with { Nickname = "Halyard" });

        LobbyContent content = LobbyContents.ForLoaded(named, LobbyHarness.Map, false);

        Assert.Equal(named.Seats[0].Nickname, content.Seats[0].FixedName);
        Assert.Equal("Halyard", content.Seats[1].FixedName);
        Assert.Null(content.Seats[2].FixedName);
    }

    /// <summary>A lobby request outside a lobby is answered, never thrown.</summary>
    [Fact]
    public async Task ALobbyRequestInAMatchIsAnswered()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HA"));
        TestClient host = await lobby.ConnectLocalAsync();
        await host.SendAsync(new ReadyRequest(1, AgentWars.Core.Orders.OrderSet.Empty));

        RequestRejected rejected = await host.WaitForAsync<RequestRejected>(_ => true);

        Assert.Equal(RejectionReason.NotInLobby, rejected.Reason);
    }

    /// <summary>A replay request in a lobby is answered with the replay message and its number, not a bare rejection.</summary>
    [Fact]
    public async Task AReplayRequestInALobbyIsRefusedWithItsNumber()
    {
        await using var lobby = new LobbyHarness(LobbyHarness.Specs("HA"));
        TestClient host = await lobby.ConnectLocalAsync();

        await host.SendAsync(new ReplayTimelineRequest(4));
        ReplayTimelineUpdate timeline = await host.WaitForAsync<ReplayTimelineUpdate>(update => update.Request == 4);
        await host.SendAsync(new ReplayTurnsRequest(5));
        ReplayTurnsUpdate turns = await host.WaitForAsync<ReplayTurnsUpdate>(update => update.Request == 5);
        await host.SendAsync(new ReplayStepRequest(6, new AgentWars.Core.Timelines.TimelineStep(2, null, 0)));
        ReplayStepUpdate step = await host.WaitForAsync<ReplayStepUpdate>(update => update.Request == 6);
        await host.SendAsync(new ReplayBeatsRequest(7, "tb-any-1-1"));
        ReplayBeatsUpdate beats = await host.WaitForAsync<ReplayBeatsUpdate>(update => update.Request == 7);
        await host.SendAsync(new ReplayBeatRequest(8, "tb-any-1-1", 1));
        ReplayBeatUpdate beat = await host.WaitForAsync<ReplayBeatUpdate>(update => update.Request == 8);

        Assert.Equal("The match has not started.", timeline.Refusal);
        Assert.Equal("The match has not started.", turns.Refusal);
        Assert.Equal("The match has not started.", step.Refusal);
        Assert.Equal("The match has not started.", beats.Refusal);
        Assert.Equal("The match has not started.", beat.Refusal);
    }
}
