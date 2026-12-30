using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests of the dedicated host that run in this process, over loopback sockets.</summary>
/// <remarks>
/// <para>Purpose: Proves that a dedicated host waits in its lobby, starts the match that the person in control asks for, ends by itself with exit code 0, leaves a match file that loads when it is stopped, plays on from that file, and reports a finished file without hosting it.</para>
/// <para>When to use: Run it after a change to the dedicated host, the hosted game or the lobby.</para>
/// <para>Expected outcome: Every case passes, with no model and no port but loopback.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DedicatedHostTests
{
    /// <summary>The longest that a test waits, which only catches a hang.</summary>
    private static readonly TimeSpan HangLimit = TimeSpan.FromMinutes(4);

    /// <summary>Writes a settings file and parses the command line of a run over it.</summary>
    private static RunnerOptions Options(TemporaryFolder folder, string settings, params string[] more)
    {
        string file = Path.Combine(folder.Path, $"settings-{Guid.NewGuid():N}.json");
        File.WriteAllText(file, settings);
        return RunnerOptions.Parse(["dedicated", "--settings", file, "--data", PackFolder.Root(), "--matches", Path.Combine(folder.Path, "matches"), .. more], RunnerEnvironment.None);
    }

    /// <summary>A new match of two human seats and a limit of turns.</summary>
    private static string TwoHumans(int turns) => $$"""{ "port": 0, "map": "western_europe", "turns": {{turns}}, "seats": [{ "kind": "human" }, { "kind": "human" }] }""";

    /// <summary>Starts a host and waits for its port.</summary>
    private static async Task<(Task<int> Running, int Port)> StartAsync(RunnerOptions options, CancellationToken token)
    {
        var port = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<int> running = Task.Run(() => DedicatedHost.RunAsync(options, token, port.SetResult), CancellationToken.None);
        Task finished = await Task.WhenAny(running, port.Task).WaitAsync(HangLimit, token);
        if (finished == running)
        {
            await running;
        }

        return (running, await port.Task);
    }

    /// <summary>Starts a host on a saved match once the run before it has let go of the file.</summary>
    /// <remarks>
    /// <para>Purpose: A stop ends the program after four seconds even when the earlier match is still closing its file, which on a busy machine it may be. A real program's end lets go of the file, and here the earlier run's close goes on in the background until it does.</para>
    /// <para>When to use: For the run after a stop.</para>
    /// <para>Expected outcome: The host and its port, or the hang limit's cancellation.</para>
    /// <para>Exceptions: A refusal of the load for any other reason.</para>
    /// </remarks>
    /// <param name="options">The options of the run.</param>
    /// <param name="token">The hang limit.</param>
    private static async Task<(Task<int> Running, int Port)> StartAfterStopAsync(RunnerOptions options, CancellationToken token)
    {
        string inUse = AgentWars.Core.Storage.MatchFileMessages.For(AgentWars.Core.Storage.MatchFileProblem.InUse);
        while (true)
        {
            try
            {
                return await StartAsync(options, token);
            }
            catch (LoadRefusedException refused) when (string.Equals(refused.Message, inUse, StringComparison.Ordinal))
            {
                await Task.Delay(100, token);
            }
        }
    }

    /// <summary>Joins as a player and takes a seat.</summary>
    private static async Task<TestClient> SitAsync(int port, string name, int seat, MapSummary summary, CancellationToken token)
    {
        ITransport<ClientMessage, HostMessage> transport = await SocketConnector.ConnectAsync(port, TimeSpan.FromSeconds(30), new SignInAttempt(name, null, [summary.Id], null), token);
        var client = new TestClient(transport, token);
        await client.SendAsync(new LobbyTakeSeatRequest(seat));
        await client.SendAsync(new LobbyHomeRequest(seat, summary.Homes[seat - 1].Id));
        return client;
    }

    /// <summary>Joins two players, starts the match from the first and waits until both are in it.</summary>
    private static async Task<(TestClient First, TestClient Second)> StartMatchAsync(int port, MapSummary summary, CancellationToken token)
    {
        TestClient first = await SitAsync(port, "Ann", 1, summary, token);
        TestClient second = await SitAsync(port, "Bob", 2, summary, token);
        // A saved match on a dedicated host may start with an empty human seat, so the start waits until the lobby shows both players seated.
        await first.WaitForAsync<LobbyStateUpdate>(state => state.Seats[0].PlayerName is not null && state.Seats[1].PlayerName is not null && (state.CanStart || state.StartNeedsConfirmation));
        await first.SendAsync(new LobbyStartRequest(true));
        await first.WaitForAsync<MatchStarting>(_ => true);
        await second.WaitForAsync<MatchStarting>(_ => true);
        return (first, second);
    }

    /// <summary>A match with two players on sockets starts from the lobby, plays its turns and ends the program by itself with code 0 and a match file.</summary>
    [Fact]
    public async Task AMatchStartsFromTheLobbyAndTheProgramEndsByItself()
    {
        using var folder = new TemporaryFolder();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(HangLimit);
        MapSummary summary = GameMapLoader.ReadSummary(PackFolder.Root(), "western_europe");
        (Task<int> running, int port) = await StartAsync(Options(folder, TwoHumans(2)), limit.Token);
        (TestClient first, TestClient second) = await StartMatchAsync(port, summary, limit.Token);
        await using TestClient ann = first;
        await using TestClient bob = second;

        await Task.WhenAll(ann.PlayToEndAsync(), bob.PlayToEndAsync());
        int result = await running.WaitAsync(limit.Token);

        Assert.Equal(0, result);
        Assert.Single(Directory.GetFiles(Path.Combine(folder.Path, "matches"), "*.sqlite"));
    }

    /// <summary>A stop says goodbye to the players, ends with a cancellation, and leaves a file that a restart with a load plays on.</summary>
    [Fact]
    public async Task AStopLeavesAFileThatAnotherRunLoadsAndPlaysOn()
    {
        using var folder = new TemporaryFolder();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(HangLimit);
        MapSummary summary = GameMapLoader.ReadSummary(PackFolder.Root(), "western_europe");
        using var stop = new CancellationTokenSource();
        (Task<int> running, int port) = await StartAsync(Options(folder, TwoHumans(5)), stop.Token);
        (TestClient first, TestClient second) = await StartMatchAsync(port, summary, limit.Token);
        await using (first)
        await using (second)
        {
            await first.WaitForViewAsync(update => update.View.TurnNumber == 1);

            await stop.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running);
            Goodbye goodbye = await first.WaitForAsync<Goodbye>(_ => true);

            Assert.Equal(GoodbyeReason.HostStopped, goodbye.Reason);
        }

        string saved = Directory.GetFiles(Path.Combine(folder.Path, "matches"), "*.sqlite").Single();
        RunnerOptions again = Options(folder, """{ "port": 0, "turns": 1 }""", "--load", saved);
        (Task<int> restarted, int newPort) = await StartAfterStopAsync(again, limit.Token);
        (TestClient third, TestClient fourth) = await StartMatchAsync(newPort, summary, limit.Token);
        await using (third)
        await using (fourth)
        {
            await Task.WhenAll(third.PlayToEndAsync(), fourth.PlayToEndAsync());
            Assert.Equal(0, await restarted.WaitAsync(limit.Token));
        }
    }

    /// <summary>A match file of a finished match is reported and not hosted, and the run ends with code 0 and no port.</summary>
    [Fact]
    public async Task AFinishedMatchIsReportedAndNotHosted()
    {
        using var folder = new TemporaryFolder();
        string matches = Path.Combine(folder.Path, "matches");
        var local = new RunnerOptions
        {
            Mode = RunnerMode.Local,
            Seats = [AgentWars.Core.Seats.SeatKind.Ai, AgentWars.Core.Seats.SeatKind.Ai],
            Turns = 1,
            Seed = 1,
            MapId = "western_europe",
            MatchesFolder = matches,
            LogLevel = LogLevel.Info,
            DataFolder = PackFolder.Root(),
        };
        await MatchRunner.RunAsync(local, TestContext.Current.CancellationToken);
        string file = Directory.GetFiles(matches, "*.sqlite").Single();
        var (database, state) = await AgentWars.Core.Storage.MatchDatabase.OpenAsync(file, PackFolders.Load(local, "western_europe"), TestContext.Current.CancellationToken);
        await using (database)
        {
            database.Store(state with { Phase = AgentWars.Core.State.MatchPhase.Ended, Result = new AgentWars.Core.Outcomes.MatchResult(AgentWars.Core.Outcomes.GameEndReason.TurnLimit, null) });
        }

        int result = await DedicatedHost.RunAsync(Options(folder, """{ "port": 0 }""", "--load", file), TestContext.Current.CancellationToken, _ => Assert.Fail("A finished match opens no door."));

        Assert.Equal(-1, result);
    }

    /// <summary>A name and a home that the file fixes are in the lobby, and an AI seat has its commander's name.</summary>
    [Fact]
    public void TheLobbyHoldsTheNamesAndHomesOfTheFile()
    {
        using var folder = new TemporaryFolder();
        RunnerOptions options = Options(folder, """
            { "map": "western_europe", "seats": [
              { "kind": "human", "name": "Ann", "home": "southern_france" },
              { "kind": "human" },
              { "kind": "ai", "name": "Rook", "home": "northern_france_belgium" } ] }
            """);
        MapSummary summary = GameMapLoader.ReadSummary(PackFolder.Root(), "western_europe");

        AgentWars.Host.Hosting.HostedLobby lobby = DedicatedLobby.ForNew(options, summary, null);

        Assert.True(lobby.Content.Dedicated);
        Assert.Equal(("Ann", "southern_france"), (lobby.Content.Seats[0].FixedName, lobby.Content.Seats[0].FixedHome));
        Assert.Null(lobby.Content.Seats[1].FixedName);
        Assert.Equal(("Rook", "northern_france_belgium"), (lobby.Content.Seats[2].CommanderName, lobby.Content.Seats[2].FixedHome));
    }

    /// <summary>The file's step losses setting reaches the match settings of the lobby.</summary>
    [Fact]
    public void TheFilesStepLossesReachTheLobbysMatchSettings()
    {
        using var folder = new TemporaryFolder();
        MapSummary summary = GameMapLoader.ReadSummary(PackFolder.Root(), "western_europe");
        RunnerOptions on = Options(folder, """{ "map": "western_europe", "step-losses": "on", "seats": [ { "kind": "human" }, { "kind": "ai" } ] }""");

        Assert.True(DedicatedLobby.ForNew(on, summary, null).Plan.Settings.StepLosses);
    }

    /// <summary>The file's consult and full-detail settings reach the plan of the match that the lobby starts.</summary>
    [Fact]
    public void TheFilesConsultAndFullDetailReachThePlan()
    {
        using var folder = new TemporaryFolder();
        MapSummary summary = GameMapLoader.ReadSummary(PackFolder.Root(), "western_europe");
        RunnerOptions on = Options(folder, """{ "map": "western_europe", "consult": "every-turn", "full-detail": true, "seats": [ { "kind": "human" }, { "kind": "ai" } ] }""");
        RunnerOptions off = Options(folder, """{ "map": "western_europe", "seats": [ { "kind": "human" }, { "kind": "ai" } ] }""");

        AgentWars.Host.Hosting.HostedMatchPlan asked = DedicatedLobby.ForNew(on, summary, null).Plan;
        AgentWars.Host.Hosting.HostedMatchPlan quiet = DedicatedLobby.ForNew(off, summary, null).Plan;

        Assert.Equal((true, AgentWars.Core.Consultations.ConsultMode.EveryTurn), (asked.FullDetail, asked.Consult));
        Assert.Equal((false, AgentWars.Core.Consultations.ConsultMode.Events), (quiet.FullDetail, quiet.Consult));
    }
}
