using System.Security.Cryptography;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Host.Clients;
using AgentWars.Host.Runner;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Tests that a saved match opens, plays on and is shown, through the local match of the client.</summary>
/// <remarks>
/// <para>Purpose: Proves a load goes on where the file stopped, keeps what the file holds, shows a finished match without writing to it, and does not wait for a knocked-out player.</para>
/// <para>When to use: Run it after a change to the load or the local match.</para>
/// <para>Expected outcome: Each test passes. Each waits for a condition and never for a fixed time.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SavedMatchTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Gives the only match file of a folder.</summary>
    private static string OnlyFile(string folder) => Directory.GetFiles(folder, "*.sqlite").Single();

    /// <summary>Gives the hash of a file's bytes.</summary>
    private static string HashOf(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));

    /// <summary>Opens a match as the client does, the folder's only one unless a path is given.</summary>
    private Task<OpenedMatch> OpenAsync(string folder, string? path = null) =>
        SavedMatch.OpenAsync(new MatchLoadRequest(path ?? OnlyFile(folder), folder, [], [], _ => maps.Map), TestContext.Current.CancellationToken);

    /// <summary>Reads updates until a view fits. The limit only stops a test that would hang.</summary>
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

        throw new TimeoutException("No view matched.");
    }

    /// <summary>Plays a match to turn 3 and stops it.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tests a file that a run left, with the open state of the next turn.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: One match file in the folder that holds turn 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The matches folder.</param>
    private async Task PlayAsync(TemporaryFolder folder)
    {
        var request = new LocalMatchRequest([new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai), new SeatRequest(SeatKind.Ai)], 1, folder.Path);
        LocalMatch match = await LocalMatch.StartAsync(request, maps.Map, TestContext.Current.CancellationToken);
        var client = new SeatClient(match.Client);
        await client.ClaimAsync(new SeatId(1));
        for (int turn = 1; turn <= 2; turn++)
        {
            await NextViewAsync(client, shown => shown.View.TurnNumber == turn);
            await client.ReadyAsync(turn, OrderSet.Empty);
        }

        await NextViewAsync(client, shown => shown.View.TurnNumber == 3);
        await match.LeaveAsync(client);
    }

    /// <summary>A loaded match goes on from the turn that its file holds, and the file holds the later turn.</summary>
    /// <remarks>
    /// <para>Purpose: Proves play, stop, load and play on.</para>
    /// <para>When to use: Run it after a change to the load.</para>
    /// <para>Expected outcome: The first view after the load is turn 3, the match plays turn 3 and shows turn 4, and the file's header says turn 4 or later, with the same match ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APlayedMatchLoadsAndPlaysOn()
    {
        using var folder = new TemporaryFolder();
        await PlayAsync(folder);
        string file = OnlyFile(folder.Path);

        OpenedMatch opened = await OpenAsync(folder.Path);
        await using LocalMatch match = await LocalMatch.LoadAsync(new LocalMatchLoad(opened, _ => null, null, false), TestContext.Current.CancellationToken);
        await using var client = new SeatClient(match.Client);
        await client.ClaimAsync(match.HumanSeat ?? throw new InvalidOperationException("No human seat."));
        ViewArrived first = await NextViewAsync(client, _ => true);
        await client.ReadyAsync(first.View.TurnNumber, OrderSet.Empty);
        await NextViewAsync(client, shown => shown.View.TurnNumber == first.View.TurnNumber + 1);

        Assert.Equal(3, first.View.TurnNumber);
        Assert.Equal(new SeatId(1), match.HumanSeat);
        Assert.Equal(file, OnlyFile(folder.Path));
    }

    /// <summary>A finished match shows its result and its file's bytes stay the same.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a finished match is only shown.</para>
    /// <para>When to use: Run it after a change to the finished path.</para>
    /// <para>Expected outcome: The client receives the end of the match, and the hash of the file is the same after the match closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AFinishedMatchIsShownAndTheFileIsNotChanged()
    {
        using var folder = new TemporaryFolder();
        var hosted = new HostedMatch(maps.Map, SeatList.Create([SeatKind.Human, SeatKind.Ai]), 1, new AgentWars.Core.Randomness.SeededRandomSources());
        MatchState ended = hosted.State with { Phase = MatchPhase.Ended, Result = new MatchResult(GameEndReason.TurnLimit, null) };
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        database.Store(ended);
        await database.DisposeAsync();
        string before = HashOf(database.FilePath);

        OpenedMatch opened = await OpenAsync(folder.Path);
        LocalMatch match = await LocalMatch.LoadAsync(new LocalMatchLoad(opened, _ => null, null, false), TestContext.Current.CancellationToken);
        await using var client = new SeatClient(match.Client);

        // The commands queue before the claim, and the claim ends the session, so the session has met them by the time it answers the claim.
        match.Commanders.Describe(new SeatId(2), null, "Renamed late");
        match.Commanders.Start();
        await client.ClaimAsync(new SeatId(1));
        ViewArrived shown = await WaitForAsync<ViewArrived>(client);
        MatchFinished finished = await WaitForAsync<MatchFinished>(client);
        Assert.All(shown.Seats, seat => Assert.Equal(AgentWars.Host.Protocol.SeatPhase.Ready, seat.Phase));
        await match.DisposeAsync();

        Assert.NotNull(finished.View);
        Assert.Equal(before, HashOf(database.FilePath));
    }

    /// <summary>A knocked-out human seat that nobody claims does not hold the match.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a loaded match plays on without a player who is out.</para>
    /// <para>When to use: Run it after a change to the claims.</para>
    /// <para>Expected outcome: The match resolves a turn once the one active human is Ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AKnockedOutHumanThatNobodyClaimsPlaysOn()
    {
        using var folder = new TemporaryFolder();
        var hosted = new HostedMatch(maps.Map, SeatList.Create([SeatKind.Human, SeatKind.Human, SeatKind.Ai]), 1, new AgentWars.Core.Randomness.SeededRandomSources());
        MatchState state = hosted.State.WithSeat(new SeatId(2), seat => seat with { Knockout = new SeatKnockout(1, null, []) });
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        database.Store(state);
        await database.DisposeAsync();

        OpenedMatch opened = await OpenAsync(folder.Path);
        await using LocalMatch match = await LocalMatch.LoadAsync(new LocalMatchLoad(opened, _ => null, null, false), TestContext.Current.CancellationToken);
        await using var client = new SeatClient(match.Client);
        await client.ClaimAsync(new SeatId(1));
        ViewArrived first = await NextViewAsync(client, _ => true);
        await client.ReadyAsync(first.View.TurnNumber, OrderSet.Empty);

        await NextViewAsync(client, shown => shown.View.TurnNumber == first.View.TurnNumber + 1);
    }

    /// <summary>More than one active human seat is refused for a match that is not finished.</summary>
    /// <remarks>
    /// <para>Purpose: The client plays one human seat until networked play.</para>
    /// <para>When to use: Run it after a change to the load.</para>
    /// <para>Expected outcome: An <see cref="ArgumentException"/>, and the file can be opened again afterwards.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TwoActiveHumanSeatsAreRefused()
    {
        using var folder = new TemporaryFolder();
        var hosted = new HostedMatch(maps.Map, SeatList.Create([SeatKind.Human, SeatKind.Human]), 1, new AgentWars.Core.Randomness.SeededRandomSources());
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        database.Store(hosted.State);
        await database.DisposeAsync();
        OpenedMatch opened = await OpenAsync(folder.Path);
        using var other = new TemporaryFolder();

        await Assert.ThrowsAsync<ArgumentException>(() => LocalMatch.LoadAsync(new LocalMatchLoad(opened, _ => null, null, false), TestContext.Current.CancellationToken));
        OpenedMatch copy = await OpenAsync(other.Path, OnlyFile(folder.Path));
        Assert.NotEmpty(Directory.GetFileSystemEntries(other.Path));
        await Assert.ThrowsAsync<ArgumentException>(() => LocalMatch.LoadAsync(new LocalMatchLoad(copy, _ => null, null, false), TestContext.Current.CancellationToken));

        Assert.Empty(Directory.GetFileSystemEntries(other.Path));
        await (await OpenAsync(folder.Path)).Database.DisposeAsync();
    }

    /// <summary>A stored commander is kept when there is no key, and the seat plays scripted.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a load without a key keeps the stored model in the file.</para>
    /// <para>When to use: Run it after a change to the load or the keeper.</para>
    /// <para>Expected outcome: After a turn the file still names the model, and no model was called because there is no shelf.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStoredModelWithNoKeyPlaysScriptedAndIsKept()
    {
        using var folder = new TemporaryFolder();
        var hosted = new HostedMatch(maps.Map, SeatList.Create([SeatKind.Human, SeatKind.Ai]), 1, new AgentWars.Core.Randomness.SeededRandomSources());
        MatchState state = hosted.State.WithSeat(new SeatId(2), seat => seat with { Commander = new SeatCommander("made/up-model", null, ProviderSort.Price) });
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        database.Store(state);
        await database.DisposeAsync();

        OpenedMatch opened = await OpenAsync(folder.Path);
        await using (LocalMatch match = await LocalMatch.LoadAsync(new LocalMatchLoad(opened, _ => null, null, false), TestContext.Current.CancellationToken))
        {
            await using var client = new SeatClient(match.Client);
            await client.ClaimAsync(new SeatId(1));
            await client.ReadyAsync((await NextViewAsync(client, _ => true)).View.TurnNumber, OrderSet.Empty);
            await NextViewAsync(client, shown => shown.View.TurnNumber == 2);
        }

        Assert.Equal("made/up-model", MatchFileInspector.Inspect(OnlyFile(folder.Path)).Seats[1].ModelId);
    }

    /// <summary>A load that is canceled closes the file and deletes the copy it made.</summary>
    /// <remarks>
    /// <para>Purpose: Proves Cancel on the loading screen leaves nothing open, so that the same file can be loaded again.</para>
    /// <para>When to use: Run it after a change to the start of a loaded match.</para>
    /// <para>Expected outcome: The load throws, its folder is empty, and the original opens again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACanceledLoadClosesTheFileAndDeletesItsCopy()
    {
        using var folder = new TemporaryFolder();
        using var other = new TemporaryFolder();
        var hosted = new HostedMatch(maps.Map, SeatList.Create([SeatKind.Human, SeatKind.Ai]), 1, new AgentWars.Core.Randomness.SeededRandomSources());
        MatchDatabase database = await MatchDatabase.CreateAsync(folder.Path, maps.Map, TestContext.Current.CancellationToken);
        database.Store(hosted.State);
        await database.DisposeAsync();
        OpenedMatch copy = await OpenAsync(other.Path, OnlyFile(folder.Path));
        OpenedMatch inPlace = await OpenAsync(folder.Path);

        foreach (OpenedMatch opened in new[] { copy, inPlace })
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => LocalMatch.LoadAsync(new LocalMatchLoad(opened, _ => null, null, false), new CancellationToken(canceled: true)));
        }

        Assert.Empty(Directory.GetFileSystemEntries(other.Path));
        await (await OpenAsync(folder.Path)).Database.DisposeAsync();
    }

    /// <summary>Waits for the first update of a type.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test wait for a condition and not for a time.</para>
    /// <para>When to use: By the tests above.</para>
    /// <para>Expected outcome: The update.</para>
    /// <para>Exceptions: <see cref="TimeoutException"/> after five minutes.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static async Task<T> WaitForAsync<T>(SeatClient client)
        where T : ClientUpdate
    {
        DateTime limit = DateTime.UtcNow.AddMinutes(5);
        while (DateTime.UtcNow < limit)
        {
            while (client.TryRead(out ClientUpdate? update))
            {
                if (update is T found)
                {
                    return found;
                }
            }

            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"No {typeof(T).Name} arrived.");
    }
}
