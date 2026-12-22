using AgentWars.Core.Maps;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Transports;

/// <summary>A dedicated host as its own operating system process, with its players in this process.</summary>
/// <remarks>
/// <para>Purpose: Proves that the program starts from a settings file, opens its door and says so, lets two players gather in its lobby and start a match, and ends by itself with exit code 0 after its last messages.</para>
/// <para>When to use: Run in a full run. The category leaves it out of targeted runs, because it starts a process.</para>
/// <para>Expected outcome: The program's exit code is 0 and its log names the port.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Trait("Category", "TwoProcess")]
public sealed class TwoProcessDedicatedTests
{
    /// <summary>The longest that the test waits, which only catches a hang.</summary>
    private static readonly TimeSpan MatchLimit = TimeSpan.FromMinutes(3);

    /// <summary>Joins as a player and takes a seat.</summary>
    private static async Task<TestClient> SitAsync(int port, string name, int seat, MapSummary summary, CancellationToken token)
    {
        ITransport<ClientMessage, HostMessage> transport = await SocketConnector.ConnectAsync(port, TimeSpan.FromSeconds(30), new SignInAttempt(name, null, [summary.Id], null), token);
        var client = new TestClient(transport, token);
        await client.SendAsync(new LobbyTakeSeatRequest(seat));
        await client.SendAsync(new LobbyHomeRequest(seat, summary.Homes[seat - 1].Id));
        return client;
    }

    /// <summary>The program waits in its lobby, starts the match that a player asks for, and exits with 0 when the match is over.</summary>
    [Fact]
    public async Task TheProgramStartsFromItsLobbyAndEndsByItself()
    {
        using var folder = new TemporaryFolder();
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(MatchLimit);
        string settings = Path.Combine(folder.Path, "settings.json");
        await File.WriteAllTextAsync(settings, """{ "port": 0, "map": "western_europe", "turns": 2, "seats": [{ "kind": "human" }, { "kind": "human" }] }""", limit.Token);
        MapSummary summary = GameMapLoader.ReadSummary(PackFolder.Root(), "western_europe");
        await using ChildProcess host = ChildProcess.Start("dedicated", "--settings", settings, "--data", PackFolder.Root(), "--matches", Path.Combine(folder.Path, "matches"));
        int port = int.Parse((await host.WaitForLineAsync("Listening on port ", limit.Token))["Listening on port ".Length..].Trim(), System.Globalization.CultureInfo.InvariantCulture);
        await using TestClient ann = await SitAsync(port, "Ann", 1, summary, limit.Token);
        await using TestClient bob = await SitAsync(port, "Bob", 2, summary, limit.Token);
        await HostedGameRig.CanStartAsync(ann);

        await ann.SendAsync(new LobbyStartRequest(true));
        await Task.WhenAll(ann.PlayToEndAsync(), bob.PlayToEndAsync());
        int exitCode = await host.WaitForExitAsync(limit.Token);

        Assert.Equal(0, exitCode);
        Assert.Contains("The match ended", host.Output);
        Assert.Single(Directory.GetFiles(Path.Combine(folder.Path, "matches"), "*.sqlite"));
    }
}
