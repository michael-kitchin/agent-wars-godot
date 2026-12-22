using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Storage;
using AgentWars.Core.Seats;
using AgentWars.Host.Clients;
using AgentWars.Host.Hosting;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Saving;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Hosting;

/// <summary>Tests of the hosted game that moves its connections between the lobby, the match and the next lobby.</summary>
/// <remarks>
/// <para>Purpose: Proves that nobody is lost, disconnected or given another player's seat when a lobby becomes a match and a match becomes a lobby again.</para>
/// <para>When to use: Run them after a change to the hosted game, the lobby or the session's closing.</para>
/// <para>Expected outcome: Every test plays over loopback sockets with TLS and the sign-in, and the host player's own client over the in-process transport.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostedGameTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A lobby becomes a match, the match ends, and the same connections gather in a second lobby and play again.</summary>
    /// <remarks>
    /// <para>Purpose: The whole round of a hosted game: the start moves every connection with its seat, the end leaves them connected and answering "The match is over.", a sign-in between the two is refused, and the next lobby takes the same connections.</para>
    /// <para>When to use: Run it after a change to the handover between sessions.</para>
    /// <para>Expected outcome: Both players play two matches with no new sign-in, and the late one is told that the match is over.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALobbyBecomesAMatchAndTheSameConnectionsPlayAnother()
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HHA"));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        await rig.SitAsync(host, 1);
        await rig.SitAsync(guest, 2);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));

        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;

        Assert.Equal(1, (await host.WaitForAsync<MatchStarting>(_ => true)).Seat);
        Assert.Equal(2, (await guest.WaitForAsync<MatchStarting>(_ => true)).Seat);
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await run.Running.WaitAsync(rig.Token);

        // The connections stay open and the room answers for the match.
        await guest.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        RequestRejected rejected = await guest.WaitForAsync<RequestRejected>(_ => true);
        Assert.Equal(RejectionReason.MatchOver, rejected.Reason);
        Assert.False(guest.Closed.IsCompleted);
        SignInRefusedException late = await Assert.ThrowsAsync<SignInRefusedException>(() => rig.JoinAsync("Late"));
        Assert.Contains("The match is over.", late.Message, StringComparison.Ordinal);

        await rig.Game.ReturnToLobbyAsync(rig.Lobby("HHA"), rig.Token);
        LobbyStateUpdate second = await guest.WaitForAsync<LobbyStateUpdate>(_ => true);
        Assert.Null(second.YourSeat);
        await rig.SitAsync(host, 1);
        await rig.SitAsync(guest, 2);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));
        HostedRun again = (await rig.Game.StartMatchAsync(rig.Token))!;
        Assert.Equal(2, (await guest.WaitForAsync<MatchStarting>(_ => true)).Seat);
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await again.Running.WaitAsync(rig.Token);
        Assert.NotSame(run, again);
    }

    /// <summary>A player whose seat moved up keeps their own seat after a drop and a rejoin.</summary>
    /// <remarks>
    /// <para>Purpose: A new match leaves an empty seat out and renumbers the rest, so the register's seats and tokens must follow. Without the remap, the token of the player at lobby seat 3 would open seat 3 of the match, or another player's seat 2.</para>
    /// <para>When to use: Run it after a change to the start or to the register's seats.</para>
    /// <para>Expected outcome: The player who sat at lobby seat 3 holds match seat 2 before and after the rejoin, and the other player holds seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APlayerWhoseSeatMovedUpRejoinsToTheirOwnSeat()
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HHHA", dedicated: true));
        await rig.OpenAsync();
        TestClient ann = await rig.JoinAsync("Ann");
        TestClient bob = await rig.JoinAsync("Bob");
        await rig.SitAsync(ann, 2);
        await rig.SitAsync(bob, 3);
        SeatToken token = await bob.WaitForAsync<SeatToken>(_ => true);
        await HostedGameRig.CanStartAsync(ann);
        await ann.SendAsync(new LobbyStartRequest(true));

        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;

        Assert.Equal(2, (await bob.WaitForAsync<MatchStarting>(_ => true)).Seat);
        string annId = rig.Game.Players.HolderOf(new SeatId(1))!;
        string bobId = rig.Game.Players.HolderOf(new SeatId(2))!;
        Assert.NotEqual(annId, bobId);
        await bob.DisposeAsync();
        await rig.WaitUntilAwayAsync(bobId);

        TestClient back = await rig.JoinAsync("Bob", rig.TokenOf(2, token));

        SeatViewUpdate view = await back.WaitForViewAsync(_ => true);
        Assert.Equal(new SeatId(2), view.View.Seat);
        Assert.Equal(new SeatId(2), rig.Game.Players.SeatOf(bobId));
        Assert.Equal(new SeatId(1), rig.Game.Players.SeatOf(annId));
        await run.DisposeAsync();
    }

    /// <summary>A start that cannot be built leaves everyone in the lobby with a sentence, and a second start works.</summary>
    /// <remarks>
    /// <para>Purpose: Nobody is disconnected by a failed build, and the lobby goes on.</para>
    /// <para>When to use: Run it after a change to the start.</para>
    /// <para>Expected outcome: The first start returns no match and the player gets a refusal and keeps the connection. The second start plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFailedStartReturnsToTheLobbyAndTheNextOneWorks()
    {
        await using var rig = new HostedGameRig(maps.Map);
        int calls = 0;
        rig.Game.BeginLobby(rig.Lobby("HA", plan: rig.Plan(loadMap: _ => Interlocked.Increment(ref calls) == 1 ? throw new IOException("no map") : maps.Map)));
        TestClient host = await rig.LocalAsync();
        await rig.SitAsync(host, 1);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));

        HostedRun? failed = await rig.Game.StartMatchAsync(rig.Token);

        Assert.Null(failed);
        RequestRejected rejected = await host.WaitForAsync<RequestRejected>(_ => true);
        Assert.Equal(RejectionReason.LobbyRefused, rejected.Reason);
        Assert.False(host.Closed.IsCompleted);
        await host.SendAsync(new LobbyStartRequest(false));
        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;
        Assert.Equal(1, (await host.WaitForAsync<MatchStarting>(_ => true)).Seat);
        await host.PlayToEndAsync();
        await run.Running.WaitAsync(rig.Token);
    }

    /// <summary>An AI seat ahead of a player never takes the home that the player picked.</summary>
    /// <remarks>
    /// <para>Purpose: The opening gives an unpicked seat the first free home among the seats before it, so an AI seat in the middle took the second home of the map and the start failed for the player who had picked it.</para>
    /// <para>When to use: Run it after a change to how a lobby's seats become a match.</para>
    /// <para>Expected outcome: The match starts, the player holds the home they picked and the AI side holds another.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnAiSeatAheadOfAPlayerLeavesThePlayersHomeAlone()
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HAH"));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        await rig.SitAsync(host, 1);
        string wanted = rig.Summary.Homes[1].Id;
        await guest.SendAsync(new LobbyTakeSeatRequest(3));
        await guest.SendAsync(new LobbyHomeRequest(3, wanted));
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));

        HostedRun? run = await rig.Game.StartMatchAsync(rig.Token);

        Assert.NotNull(run);
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await run.Running.WaitAsync(rig.Token);
    }

    /// <summary>A host player who leaves while every other side is ready finds the turn still open in the file.</summary>
    /// <remarks>
    /// <para>Purpose: A seat whose client has gone is vacant and counts as ready, so a host player's client that closed before the game would let the host play the turn without the player.</para>
    /// <para>When to use: Run it after a change to how the host player leaves.</para>
    /// <para>Expected outcome: The match has ended before the client gives up its seat, and the match file holds turn 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHostPlayerWhoLeavesKeepsTheOpenTurnInTheFile()
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HHA"));
        await rig.OpenAsync();
        HostedRun? run = null;
        bool matchHadEnded = false;
        var recording = new RecordingTransport(await rig.Game.AttachLocalAsync(rig.Token)) { Closing = () => matchHadEnded = run?.Running.IsCompleted == true };
        var host = new SeatClient(recording);
        TestClient guest = await rig.JoinAsync("Guest");
        await host.Lobby.TakeSeatAsync(1);
        await host.Lobby.PickHomeAsync(1, rig.Summary.Homes[0].Id);
        await rig.SitAsync(guest, 2);
        while (!recording.Received.OfType<LobbyStateUpdate>().Any(state => state.CanStart))
        {
            await Task.Delay(10, rig.Token);
        }

        await host.Lobby.StartAsync();
        run = (await rig.Game.StartMatchAsync(rig.Token))!;
        await guest.WaitForAsync<MatchStarting>(_ => true);
        await guest.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await guest.WaitForViewAsync(shown => shown.Seats.Count(seat => seat.Seat.Number > 1 && seat.Phase == SeatPhase.Ready) == 2);

        await rig.Game.LeaveAsync(host);

        Assert.True(matchHadEnded);
        string file = Assert.Single(Directory.GetFiles(rig.Folder, "*.sqlite"));
        Assert.Equal(1, MatchStateReader.Read(file, maps.Map).TurnNumber);
    }

    /// <summary>A player who signs in while the match is being built waits for it and lands in it.</summary>
    /// <remarks>
    /// <para>Purpose: A sign-in that finishes during the change must not reach the lobby that is closing, nor be lost.</para>
    /// <para>When to use: Run it after a change to how connections reach a stage.</para>
    /// <para>Expected outcome: The late player's lobby request is answered by the match with a rejection, which the lobby never gives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASignInDuringTheChangeLandsInTheMatch()
    {
        await using var rig = new HostedGameRig(maps.Map);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new SemaphoreSlim(0);
        rig.Game.BeginLobby(rig.Lobby("HA", plan: rig.Plan(loadMap: _ =>
        {
            entered.TrySetResult();
            release.Wait();
            return maps.Map;
        })));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        await rig.SitAsync(host, 1);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));
        Task<HostedRun?> starting = rig.Game.StartMatchAsync(rig.Token);
        await entered.Task.WaitAsync(rig.Token);

        TestClient late = await rig.JoinAsync("Late");
        release.Release();
        HostedRun run = (await starting)!;

        await late.SendAsync(new LobbyChatRequest("hello"));
        RequestRejected rejected = await late.WaitForAsync<RequestRejected>(_ => true);
        Assert.Equal(RejectionReason.NotInLobby, rejected.Reason);
        await host.PlayToEndAsync();
        await run.Running.WaitAsync(rig.Token);
    }

    /// <summary>The door opens, closes and opens again on a free port, in the lobby and during the match, and keeps the players.</summary>
    /// <remarks>
    /// <para>Purpose: Closing the door stops new sign-ins and keeps the connected players, and opening it again lets players in on the same certificate.</para>
    /// <para>When to use: Run it after a change to the door.</para>
    /// <para>Expected outcome: A connected player is still served after the door closed, nobody can connect while it is closed, and the reopened door answers during the match, where a refused sign-in names the seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheDoorOpensClosesAndOpensAgainAndKeepsThePlayers()
    {
        await using var rig = new HostedGameRig(maps.Map);
        await Assert.ThrowsAsync<InvalidOperationException>(() => rig.OpenAsync());
        rig.Game.BeginLobby(rig.Lobby("HHHA", dedicated: true));
        int first = await rig.OpenAsync();
        byte[] fingerprint = rig.Game.Fingerprint!;
        TestClient guest = await rig.JoinAsync("Guest");
        Assert.True(rig.Game.IsOpen);
        Assert.Equal(first, rig.Game.Port);

        await rig.Game.CloseDoorAsync();

        Assert.False(rig.Game.IsOpen);
        Assert.Equal(0, rig.Game.Port);
        await rig.SitAsync(guest, 2);
        await guest.WaitForAsync<LobbyStateUpdate>(state => state.YourSeat == 2);
        await rig.OpenAsync();
        Assert.Equal(fingerprint, rig.Game.Fingerprint);
        await HostedGameRig.CanStartAsync(guest);
        await guest.SendAsync(new LobbyStartRequest(true));
        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;
        await rig.Game.CloseDoorAsync();
        await rig.OpenAsync();

        // A new match leaves empty seats out, so the reopened door still answers, and says that no seat is free.
        SignInRefusedException full = await Assert.ThrowsAsync<SignInRefusedException>(() => rig.JoinAsync("During"));
        Assert.Contains("seat", full.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(guest.Closed.IsCompleted);
        await guest.PlayToEndAsync();
        await run.Running.WaitAsync(rig.Token);
    }

    /// <summary>A player who drops while the match is being built does not stop the start, and the match goes on without them.</summary>
    /// <remarks>
    /// <para>Purpose: A drop during the change must reach the new session and not be lost with the lobby's queue.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: The match starts, the dropped player's seat follows standing orders and the other player plays it to the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APlayerWhoDropsDuringTheChangeDoesNotStopTheMatch()
    {
        await using var rig = new HostedGameRig(maps.Map);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new SemaphoreSlim(0);
        rig.Game.BeginLobby(rig.Lobby("HHA", plan: rig.Plan(loadMap: _ =>
        {
            entered.TrySetResult();
            release.Wait();
            return maps.Map;
        })));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        await rig.SitAsync(host, 1);
        await rig.SitAsync(guest, 2);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));
        Task<HostedRun?> starting = rig.Game.StartMatchAsync(rig.Token);
        await entered.Task.WaitAsync(rig.Token);

        await guest.DisposeAsync();
        release.Release();
        HostedRun run = (await starting)!;

        await host.PlayToEndAsync();
        await run.Running.WaitAsync(rig.Token);
    }

    /// <summary>A player who was away when the match ended returns to the next lobby with the token.</summary>
    /// <remarks>
    /// <para>Purpose: The register keeps tokens for the whole run, and the seats are cleared for the new lobby.</para>
    /// <para>When to use: Run it after a change to the register or the way back.</para>
    /// <para>Expected outcome: The returning player is in the second lobby with no seat, and can take one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APlayerWhoWasAwayAtTheEndReturnsToTheSecondLobby()
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HHA"));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        await rig.SitAsync(host, 1);
        await rig.SitAsync(guest, 2);
        SeatToken token = await guest.WaitForAsync<SeatToken>(_ => true);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));
        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;
        RejoinToken rejoin = rig.TokenOf(2, token);
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await run.Running.WaitAsync(rig.Token);
        await guest.DisposeAsync();

        await rig.Game.ReturnToLobbyAsync(rig.Lobby("HHA"), rig.Token);
        await rig.WaitUntilAwayAsync(rejoin.PlayerId);
        TestClient back = await rig.JoinAsync("Guest", rejoin);

        LobbyStateUpdate state = await back.WaitForAsync<LobbyStateUpdate>(_ => true);
        Assert.Null(state.YourSeat);
        await rig.SitAsync(back, 2);
        await back.WaitForAsync<LobbyStateUpdate>(update => update.YourSeat == 2);
    }

    /// <summary>A saved match with two humans is hosted from its lobby, played on and ends over the same connections.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded lobby fixes the map, the seats and the homes, and the match continues the saved turns.</para>
    /// <para>When to use: Run it after a change to the loaded start.</para>
    /// <para>Expected outcome: Both players are seated in their own seats and play two more turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASavedMatchWithTwoHumansIsHostedAndPlayedOn()
    {
        using var folder = new TemporaryFolder();
        await MatchRunner.RunAsync(new RunnerOptions
        {
            Mode = RunnerMode.Local,
            Seats = [AgentWars.Core.Seats.SeatKind.Human, AgentWars.Core.Seats.SeatKind.Human, AgentWars.Core.Seats.SeatKind.Ai],
            Turns = 1,
            Seed = 1,
            MapId = "western_europe",
            MatchesFolder = folder.Path,
            LogLevel = LogLevel.Info,
            Ai = ModelOptions.Scripted,
        }, TestContext.Current.CancellationToken);
        await using var rig = new HostedGameRig(maps.Map);
        OpenedMatch opened = await SavedMatch.OpenAsync(new MatchLoadRequest(Directory.GetFiles(folder.Path, "*.sqlite").Single(), folder.Path, [], [], _ => maps.Map), TestContext.Current.CancellationToken);
        int saved = opened.State.TurnNumber;
        HostedMatchPlan plan = HostedMatchPlan.ForLoaded(opened, null, null) with { TurnLimit = saved + 1 };
        rig.Game.BeginLobby(new HostedLobby(AgentWars.Host.Lobby.LobbyContents.ForLoaded(opened.State, rig.Summary, dedicated: false), plan));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        await host.SendAsync(new LobbyTakeSeatRequest(1));
        await guest.SendAsync(new LobbyTakeSeatRequest(2));
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));

        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;

        Assert.Equal(1, (await host.WaitForAsync<MatchStarting>(_ => true)).Seat);
        Assert.Equal(2, (await guest.WaitForAsync<MatchStarting>(_ => true)).Seat);
        SeatViewUpdate first = await guest.WaitForViewAsync(_ => true);
        Assert.Equal(saved, first.View.TurnNumber);
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await run.Running.WaitAsync(rig.Token);
    }

    /// <summary>Closing says goodbye in the lobby, in the match and between matches.</summary>
    /// <remarks>
    /// <para>Purpose: Whatever the state, a close ends every connection with a reason.</para>
    /// <para>When to use: Run it after a change to the close.</para>
    /// <para>Expected outcome: The guest reads a goodbye in each state, and a game that was closed refuses to begin a lobby.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("lobby")]
    [InlineData("match")]
    [InlineData("between")]
    public async Task ACloseSaysGoodbyeInEveryState(string state)
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HHA", dedicated: false, plan: rig.Plan(turns: state == "between" ? 1 : int.MaxValue)));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        // The guest is in the lobby once it is told the lobby. A close during its sign-in is not what this test is about.
        await guest.WaitForAsync<LobbyStateUpdate>(_ => true);
        if (state != "lobby")
        {
            await rig.SitAsync(host, 1);
            await rig.SitAsync(guest, 2);
            await HostedGameRig.CanStartAsync(host);
            await host.SendAsync(new LobbyStartRequest(true));
            HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;
            if (state == "between")
            {
                await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
                await run.Running.WaitAsync(rig.Token);
            }
        }

        await rig.Game.CloseAsync();

        await guest.Closed.WaitAsync(rig.Token);
        Goodbye goodbye = guest.Received.OfType<Goodbye>().Last();
        Assert.Equal(GoodbyeReason.HostLeft, goodbye.Reason);
        Assert.ThrowsAny<InvalidOperationException>(() => rig.Game.BeginLobby(rig.Lobby("HA")));
    }

    /// <summary>Leaving the lobby of a saved match gives its file back.</summary>
    /// <remarks>
    /// <para>Purpose: The file is locked while it is open, so the player could otherwise not load it again before the program ends.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: The same file opens again after the game closed.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public async Task ClosingTheLobbyOfASavedMatchUnlocksItsFile()
    {
        using var folder = new TemporaryFolder();
        await MatchRunner.RunAsync(new RunnerOptions
        {
            Mode = RunnerMode.Local,
            Seats = [AgentWars.Core.Seats.SeatKind.Human, AgentWars.Core.Seats.SeatKind.Ai],
            Turns = 1,
            Seed = 1,
            MapId = "western_europe",
            MatchesFolder = folder.Path,
            LogLevel = LogLevel.Info,
            Ai = ModelOptions.Scripted,
        }, TestContext.Current.CancellationToken);
        var request = new MatchLoadRequest(Directory.GetFiles(folder.Path, "*.sqlite").Single(), folder.Path, [], [], _ => maps.Map);
        await using var rig = new HostedGameRig(maps.Map);
        HostedLobbies.BeginLoaded(rig.Game, await SavedMatch.OpenAsync(request, TestContext.Current.CancellationToken), rig.Summary, null, null);

        await rig.Game.CloseAsync();

        OpenedMatch again = await SavedMatch.OpenAsync(request, TestContext.Current.CancellationToken);
        await again.DiscardAsync();
        Assert.True(File.Exists(request.Path));
    }
}
