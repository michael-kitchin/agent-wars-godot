using AgentWars.Core.Logging;
using AgentWars.Host.Hosting;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Hosting;

/// <summary>Tests of a lobby whose own handling fails, and of a start that cannot be built.</summary>
/// <remarks>
/// <para>Purpose: Proves that a fault in the lobby's loop leaves everyone in the lobby with one sentence that points to the host's log, every time, that the log holds the fault once with its stack and then by type only, and that a build that fails says so and logs no path.</para>
/// <para>When to use: Run them after a change to the lobby's loop or to the hosted game's start.</para>
/// <para>Expected outcome: Each test passes. The faults come from a lobby whose map lookup throws, and every wait is for a message, never for a duration.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
[Collection("SharedLogger")]
public sealed class HostedGameLobbyFaultTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The sentence that the players of a lobby read after a fault in its loop.</summary>
    private const string LobbyFault = "Something went wrong on the host, and the last change may not have been made. The host's log has the details.";

    /// <summary>A lobby fault tells everyone, and the lobby goes on and answers the next request.</summary>
    [Fact]
    public async Task ALobbyFaultTellsEveryoneAndTheLobbyGoesOn()
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(FaultyLobby(rig));
        TestClient host = await rig.LocalAsync();
        Task starting = KeepStartingAsync(rig);

        await host.SendAsync(new LobbyMapRequest("faulty", true));
        RequestRejected rejected = await host.WaitForAsync<RequestRejected>(_ => true);
        await host.SendAsync(new LobbyChatRequest("hello"));
        LobbyChatUpdate chat = await host.WaitForAsync<LobbyChatUpdate>(update => update.Lines.Any(line => line.Text == "hello"));

        Assert.Equal(RejectionReason.LobbyRefused, rejected.Reason);
        Assert.Equal(LobbyFault, rejected.Detail);
        Assert.NotEmpty(chat.Lines);
        Assert.False(starting.IsCompleted);
    }

    /// <summary>A fault that comes back each time keeps the lobby up, and a request after the seventh fault is still answered.</summary>
    [Fact]
    public async Task FaultsThatComeBackKeepTheLobbyUp()
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(FaultyLobby(rig));
        TestClient host = await rig.LocalAsync();
        Task starting = KeepStartingAsync(rig);

        for (int index = 0; index < 7; index++)
        {
            await host.SendAsync(new LobbyMapRequest("faulty", true));
            Assert.Equal(LobbyFault, (await host.WaitForAsync<RequestRejected>(_ => true)).Detail);
        }

        await host.SendAsync(new LobbyChatRequest("still here"));
        await host.WaitForAsync<LobbyChatUpdate>(update => update.Lines.Any(line => line.Text == "still here"));
        Assert.False(starting.IsCompleted);
    }

    /// <summary>The first five faults are logged whole, and the sixth only by its type.</summary>
    [Fact]
    public async Task TheSixthFaultIsLoggedWithoutAStack()
    {
        using var log = new CapturedLog();
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(FaultyLobby(rig));
        TestClient host = await rig.LocalAsync();
        Task starting = KeepStartingAsync(rig);

        for (int index = 0; index < 6; index++)
        {
            await host.SendAsync(new LobbyMapRequest("faulty", true));
            await host.WaitForAsync<RequestRejected>(_ => true);
        }

        string[] whole = [.. log.Lines.Where(line => line.StartsWith("The lobby failed: ", StringComparison.Ordinal))];
        string[] again = [.. log.Lines.Where(line => line.StartsWith("The lobby failed again", StringComparison.Ordinal))];
        Assert.Equal(5, whole.Length);
        Assert.All(whole, line => Assert.Contains("   at ", line, StringComparison.Ordinal));
        Assert.Equal("The lobby failed again (InvalidOperationException)", Assert.Single(again));
        Assert.False(starting.IsCompleted);
    }

    /// <summary>A build that fails says that the host's log has the details, logs the type and a frame and not the path, and the lobby goes on.</summary>
    [Fact]
    public async Task AMatchThatCannotBeBuiltNamesTheLogAndLogsNoPath()
    {
        using var log = new CapturedLog();
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HA", plan: rig.Plan(loadMap: _ => throw new InvalidOperationException("Cannot read D:/Saves/example.sqlite"))));
        TestClient host = await rig.LocalAsync();
        await rig.SitAsync(host, 1);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));

        HostedRun? failed = await rig.Game.StartMatchAsync(rig.Token);

        Assert.Null(failed);
        RequestRejected rejected = await host.WaitForAsync<RequestRejected>(_ => true);
        Assert.Equal("The match could not be started. Nothing was changed. The host's log has the details.", rejected.Detail);
        string line = Assert.Single(log.Lines, entry => entry.StartsWith("The match could not be built", StringComparison.Ordinal));
        Assert.Contains(nameof(InvalidOperationException), line, StringComparison.Ordinal);
        Assert.Contains("   at ", line, StringComparison.Ordinal);
        Assert.DoesNotContain("example.sqlite", line, StringComparison.Ordinal);
        await host.SendAsync(new LobbyChatRequest("after"));
        await host.WaitForAsync<LobbyChatUpdate>(update => update.Lines.Any(chat => chat.Text == "after"));
    }

    /// <summary>Makes a lobby whose map lookup throws, so that a map request fails inside the loop.</summary>
    /// <param name="rig">The rig.</param>
    private static HostedLobby FaultyLobby(HostedGameRig rig)
    {
        HostedLobby lobby = rig.Lobby("HA");
        return lobby with { Content = lobby.Content with { FindMap = _ => throw new InvalidOperationException("A test fault") } };
    }

    /// <summary>Runs the start loop that a client runs, which resumes the lobby after each fault, until the game closes.</summary>
    /// <param name="rig">The rig.</param>
    private static Task KeepStartingAsync(HostedGameRig rig) => Task.Run(async () =>
    {
        try
        {
            while (await rig.Game.StartMatchAsync(rig.Token) is null)
            {
            }
        }
        catch (OperationCanceledException)
        {
            // The game closed.
        }
    });
}
