using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Commanders;
using AgentWars.Host.Hosting;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Saving;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Hosting;

/// <summary>Checks that a saved match opened in the client's hosted lobby starts with planning off.</summary>
/// <remarks>
/// <para>Purpose: A load leaves planning off until the player presses Start, so a model-led seat does not call its model unasked. The host player of an in-process hosted match has commander controls, so the lobby can start it off.</para>
/// <para>When to use: Run it after a change to the hosted load or to the next lobby's plan.</para>
/// <para>Expected outcome: Planning is off and the model server gets no chat request.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostedLoadPlanningTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A made-up key for this test only.</summary>
    private const string FakeKey = "test-key-not-real";

    /// <summary>An empty model list.</summary>
    private const string ModelList = """{"data":[]}""";

    /// <summary>A scripted model reply that holds every unit, with a cost so that the commander card has one.</summary>
    private const string Reply = """
        {"provider":"Scripted","choices":[{"finish_reason":"stop","message":{"content":"{\"strategy\":\"Hold.\",\"propaganda\":\"\",\"orders\":[]}"}}],
         "usage":{"cost":0.002,"prompt_tokens":150,"completion_tokens":20}}
        """;

    /// <summary>Plays one turn with a model-led seat against a scripted server, so that the file names the model.</summary>
    private static async Task SaveAModelLedMatchAsync(string folder, CancellationToken cancellationToken)
    {
        await using var server = new ScriptedModelServer();
        server.Enqueue(ScriptedReply.Text(200, ModelList));
        for (int index = 0; index < 24; index++)
        {
            server.Enqueue(ScriptedReply.Text(200, Reply));
        }

        await MatchRunner.RunAsync(new RunnerOptions
        {
            Mode = RunnerMode.Local,
            Seats = [SeatKind.Human, SeatKind.Ai, SeatKind.Ai],
            Turns = 1,
            Seed = 1,
            MapId = "western_europe",
            MatchesFolder = folder,
            LogLevel = Core.Logging.LogLevel.Info,
            Ai = ModelOptions.Parse(new Dictionary<string, string> { ["--ai-models"] = "scripted/one,scripted/two" }, 2),
            AiKey = new ApiKey(FakeKey),
            ModelServiceAddress = server.Address,
        }, cancellationToken);
    }

    /// <summary>The lobby's Load saved match starts with planning off and calls no model before Start.</summary>
    [Fact]
    public async Task ALoadedMatchInTheHostedLobbyStartsWithPlanningOff()
    {
        using var folder = new TemporaryFolder();
        await SaveAModelLedMatchAsync(folder.Path, TestContext.Current.CancellationToken);
        await using var server = new ScriptedModelServer();
        using var shelf = new ModelShelf(server.Address);
        await using var rig = new HostedGameRig(maps.Map);
        OpenedMatch opened = await SavedMatch.OpenAsync(new MatchLoadRequest(Directory.GetFiles(folder.Path, "*.sqlite").Single(), folder.Path, [], [], _ => maps.Map), TestContext.Current.CancellationToken);
        var choices = new NewLobbyRequest
        {
            Map = rig.Summary,
            Seats = [],
            Settings = opened.State.Settings,
            Seed = 1,
            LoadMap = _ => maps.Map,
            FindMap = _ => rig.Summary,
            MatchesFolder = folder.Path,
            Models = shelf,
        };

        HostedLobbies.BeginLoaded(rig.Game, opened, rig.Summary, _ => new ApiKey(FakeKey), choices);
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        await host.SendAsync(new LobbyTakeSeatRequest(1));
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(true));
        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;
        await host.WaitForViewAsync(_ => true);

        Assert.True(run.Commanders.AnySideHasModel);
        Assert.False(run.Commanders.PlanningOn);
        Assert.DoesNotContain(server.Requests, request => request.Path.EndsWith("chat/completions", StringComparison.Ordinal));
    }

    /// <summary>A dedicated host's load keeps planning on, because nobody there can press Start.</summary>
    [Fact]
    public async Task ADedicatedHostsLoadKeepsPlanningOn()
    {
        using var folder = new TemporaryFolder();
        await SaveAModelLedMatchAsync(folder.Path, TestContext.Current.CancellationToken);
        string saved = Directory.GetFiles(folder.Path, "*.sqlite").Single();
        string settings = Path.Combine(folder.Path, "settings.json");
        await File.WriteAllTextAsync(settings, """{ "port": 0 }""", TestContext.Current.CancellationToken);
        RunnerOptions options = RunnerOptions.Parse(["dedicated", "--settings", settings, "--data", PackFolder.Root(), "--matches", folder.Path, "--load", saved], RunnerEnvironment.None);
        OpenedMatch opened = await SavedMatch.OpenAsync(new MatchLoadRequest(saved, folder.Path, [], [], _ => maps.Map), TestContext.Current.CancellationToken);
        await using var closing = opened.Database;

        HostedLobby lobby = DedicatedLobby.ForLoaded(options, opened, GameMapLoader.ReadSummary(PackFolder.Root(), "western_europe"), null);

        Assert.True(lobby.Plan.AutoStartAi);
    }

    /// <summary>The match after a loaded one starts with planning on again.</summary>
    [Fact]
    public async Task ANewMatchAfterALoadedOneStartsWithPlanningOn()
    {
        using var folder = new TemporaryFolder();
        await SaveAModelLedMatchAsync(folder.Path, TestContext.Current.CancellationToken);
        await using var rig = new HostedGameRig(maps.Map);
        OpenedMatch opened = await SavedMatch.OpenAsync(new MatchLoadRequest(Directory.GetFiles(folder.Path, "*.sqlite").Single(), folder.Path, [], [], _ => maps.Map), TestContext.Current.CancellationToken);
        await using var closing = opened.Database;
        LobbyContent content = LobbyContents.ForLoaded(opened.State, rig.Summary, dedicated: false);
        var loaded = new HostedLobby(content, HostedMatchPlan.ForLoaded(opened, null, null) with { AutoStartAi = false });
        var start = new LobbyStart(
            "western_europe",
            [new LobbyStartSeat { Original = 1, Number = 1, Kind = LobbySeatKind.Human, HomeId = null, Name = "Host", CommanderName = string.Empty, Model = null, PlayerId = null, Empty = false, HandedToAi = false }],
            content.Settings,
            true);

        Assert.True(NextLobby.After(loaded, start).Plan.AutoStartAi);
    }
}
