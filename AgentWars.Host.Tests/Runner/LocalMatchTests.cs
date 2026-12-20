using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Host.Clients;
using AgentWars.Host.Runner;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests the match that the client starts inside its own process.</summary>
/// <remarks>
/// <para>Purpose: Proves the client's only door into the host: one human seat plays, an all-AI match waits for each request, chosen homes are used, and disposing ends cleanly.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The loaded map.</param>
public sealed class LocalMatchTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A human seat plays three turns with empty orders.</summary>
    /// <remarks>
    /// <para>Purpose: The ordinary game: one human against AI seats.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The turns advance one at a time, each with the playback of the turn before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHumanMatchPlaysThreeTurnsWithEmptyOrders()
    {
        using var folder = new TemporaryFolder();
        await using LocalMatch match = await LocalMatch.StartAsync(Request(folder, SeatKind.Human, SeatKind.Ai, SeatKind.Ai), maps.Map, TestContext.Current.CancellationToken);
        await using var client = new SeatClient(match.Client);
        await client.ClaimAsync(new SeatId(1));

        for (int turn = 1; turn <= 3; turn++)
        {
            ViewArrived view = await NextViewAsync(client, shown => shown.View.TurnNumber == turn);
            Assert.Equal(turn == 1, view.Playback is null);
            await client.ReadyAsync(turn, OrderSet.Empty);
        }

        ViewArrived fourth = await NextViewAsync(client, shown => shown.View.TurnNumber == 4);
        Assert.Equal(3, fourth.Playback?.TurnNumber);
    }

    /// <summary>A client's match writes automatic saves into the folder of its matches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the client's match passes the automatic save folder to its file, and that each save reads back as a turn of the match.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: At least one file in the folder after two turns, each a readable match file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AClientMatchWritesAutomaticSaves()
    {
        using var folder = new TemporaryFolder();
        await using (LocalMatch match = await LocalMatch.StartAsync(Request(folder, SeatKind.Human, SeatKind.Ai), maps.Map, TestContext.Current.CancellationToken))
        {
            await using var client = new SeatClient(match.Client);
            await client.ClaimAsync(new SeatId(1));
            await NextViewAsync(client, shown => shown.View.TurnNumber == 1);
            await client.ReadyAsync(1, OrderSet.Empty);
            await NextViewAsync(client, shown => shown.View.TurnNumber == 2);
        }

        string saves = Path.Combine(folder.Path, AgentWars.Core.Storage.AutosaveFolder.FolderName);
        string[] files = Directory.GetFiles(saves);
        Assert.NotEmpty(files);
        Assert.All(files, file => Assert.True(AgentWars.Core.Storage.AutosaveFolder.IsAutosaveName(Path.GetFileName(file))));
        Assert.All(files, file => Assert.True(AgentWars.Core.Storage.MatchStateReader.Read(file, maps.Map).TurnNumber >= 1));
    }

    /// <summary>An all-AI match waits for each request.</summary>
    /// <remarks>
    /// <para>Purpose: The client's own matches run only as fast as the observer asks.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: No turn passes until the observer asks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnAllAiMatchWaitsForEachRequest()
    {
        using var folder = new TemporaryFolder();
        await using LocalMatch match = await LocalMatch.StartAsync(Request(folder, SeatKind.Ai, SeatKind.Ai), maps.Map, TestContext.Current.CancellationToken);
        await using var client = new SeatClient(match.Client);
        await client.ObserveAsync(null);
        ViewArrived first = await NextViewAsync(client, _ => true);
        Assert.True(first.IsObserving);
        await Task.Delay(400, TestContext.Current.CancellationToken);
        while (client.TryRead(out ClientUpdate? idle))
        {
            Assert.True(idle is not ViewArrived { View.TurnNumber: not 1 }, $"A turn passed without a request: {idle}");
        }

        await client.ReadyAsync(1, OrderSet.Empty);
        ViewArrived second = await NextViewAsync(client, shown => shown.View.TurnNumber == 2);

        Assert.Equal(1, second.Playback?.TurnNumber);
    }

    /// <summary>A seat that asks for a home gets it, and a home asked for twice fails.</summary>
    /// <remarks>
    /// <para>Purpose: The new-game screen lets each seat choose.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The chosen home in the seat's summary, and an argument exception for a repeat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ChosenHomesAreUsedAndARepeatedHomeFails()
    {
        MapSummary summary = GameMapLoader.ReadSummary(PackFolder.Root(), "western_europe");
        string chosen = summary.Homes[^1].Id;
        using var folder = new TemporaryFolder();
        ImmutableArray<SeatRequest> seats = [new(SeatKind.Ai, chosen), new(SeatKind.Ai)];
        await using LocalMatch match = await LocalMatch.StartAsync(new LocalMatchRequest(seats, 1, folder.Path), maps.Map, TestContext.Current.CancellationToken);
        await using var client = new SeatClient(match.Client);
        await client.ObserveAsync(null);

        ViewArrived view = await NextViewAsync(client, _ => true);

        Assert.Equal(chosen, view.View.Seats[0].HomeId);
        ImmutableArray<SeatRequest> twice = [new(SeatKind.Ai, chosen), new(SeatKind.Ai, chosen)];
        await Assert.ThrowsAnyAsync<ArgumentException>(() => LocalMatch.StartAsync(new LocalMatchRequest(twice, 1, folder.Path), maps.Map, TestContext.Current.CancellationToken));
    }

    /// <summary>More than one human seat is refused.</summary>
    /// <remarks>
    /// <para>Purpose: The client plays one human seat until networked multiplayer.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: An argument exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task MoreThanOneHumanSeatIsRefused()
    {
        using var folder = new TemporaryFolder();

        await Assert.ThrowsAsync<ArgumentException>(() => LocalMatch.StartAsync(Request(folder, SeatKind.Human, SeatKind.Human), maps.Map, TestContext.Current.CancellationToken));
    }

    /// <summary>Disposing in the middle of a turn ends cleanly.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving a match must stop the session and close the file.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The session task is complete after disposal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task DisposingDuringATurnEndsCleanly()
    {
        using var folder = new TemporaryFolder();
        LocalMatch match = await LocalMatch.StartAsync(Request(folder, SeatKind.Human, SeatKind.Ai), maps.Map, TestContext.Current.CancellationToken);
        var client = new SeatClient(match.Client);
        await client.ClaimAsync(new SeatId(1));
        await NextViewAsync(client, _ => true);

        await match.DisposeAsync();
        await client.DisposeAsync();

        Assert.True(match.Running.IsCompletedSuccessfully);
    }

    /// <summary>A player who leaves while every other side is ready finds the turn still open in the file.</summary>
    /// <remarks>
    /// <para>Purpose: A seat whose client has gone is vacant and counts as ready, so a client that closed before its match would let the host play the turn without the player.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The session has ended before the client gives up its seat, and the match file holds turn 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task LeavingKeepsTheOpenTurnInTheFile()
    {
        using var folder = new TemporaryFolder();
        LocalMatch match = await LocalMatch.StartAsync(Request(folder, SeatKind.Human, SeatKind.Ai), maps.Map, TestContext.Current.CancellationToken);
        bool sessionHadEnded = false;
        var client = new SeatClient(new RecordingTransport(match.Client) { Closing = () => sessionHadEnded = match.Running.IsCompleted });
        await client.ClaimAsync(new SeatId(1));
        await NextViewAsync(client, shown => shown.Seats.Any(seat => seat.Kind == SeatKind.Ai && seat.Phase == AgentWars.Host.Protocol.SeatPhase.Ready));

        await match.LeaveAsync(client);

        Assert.True(sessionHadEnded);
        Assert.True(match.Running.IsCompletedSuccessfully);
        string file = Assert.Single(Directory.GetFiles(folder.Path, "*.sqlite"));
        Assert.Equal(1, AgentWars.Core.Storage.MatchStateReader.Read(file, maps.Map).TurnNumber);
    }

    /// <summary>Builds a request for the seats.</summary>
    /// <remarks>
    /// <para>Purpose: A match with the given kinds and a match file in a temporary folder.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The folder for the match file.</param>
    /// <param name="kinds">The kind of each seat.</param>
    private static LocalMatchRequest Request(TemporaryFolder folder, params SeatKind[] kinds) =>
        new([.. kinds.Select(kind => new SeatRequest(kind))], 1, folder.Path);

    /// <summary>Polls a client for the next view that satisfies a condition.</summary>
    /// <remarks>
    /// <para>Purpose: A test needs to wait, which a screen never does.</para>
    /// <para>When to use: By the tests above.</para>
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
