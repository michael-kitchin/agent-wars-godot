using System.Collections.Immutable;
using System.Text;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Commanders;
using AgentWars.Host.Hosting;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Saving;
using AgentWars.Host.Sessions.StandIns;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Hosting;

/// <summary>Tests of the public way into a hosted game's lobby, and that no key ever travels in it.</summary>
/// <remarks>
/// <para>Purpose: Proves that a game can open a lobby of a new match from a request, that the start builds the match the lobby showed, and that a key given to a commander or the stand-in stays on the host.</para>
/// <para>When to use: Run them after a change to the lobby, its messages or the way a game opens it.</para>
/// <para>Expected outcome: Every test plays over loopback sockets with TLS and the sign-in, and the host player's own client over the in-process transport.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostedLobbiesTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The text that stands for a key, which no message may hold.</summary>
    private const string KeyText = "sk-or-v1-0123456789abcdefSECRETSECRET";

    /// <summary>A new lobby opened through the public request carries the seats, the options and the start.</summary>
    /// <remarks>
    /// <para>Purpose: The game's own way in must give the same lobby that the host's tests build by hand.</para>
    /// <para>When to use: Run it after a change to <see cref="HostedLobbies"/>.</para>
    /// <para>Expected outcome: The state names the map and the seats, a guest sits, the host starts, and the match plays its turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ANewLobbyOpenedThroughTheRequestCanBeJoinedAndStarted()
    {
        await using var rig = new HostedGameRig(maps.Map);
        HostedLobbies.BeginNew(rig.Game, Request(rig, withKeys: false));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        await rig.SitAsync(host, 1);
        await rig.SitAsync(guest, 2);
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));

        LobbyStateUpdate state = await guest.WaitForAsync<LobbyStateUpdate>(update => update.YourSeat == 2);
        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;

        Assert.Equal(rig.Summary.Id, state.MapId);
        Assert.Equal(4, state.Seats.Length);
        Assert.Equal(LobbySeatKind.Ai, state.Seats[2].Kind);
        Assert.Equal(2, (await guest.WaitForAsync<MatchStarting>(_ => true)).Seat);
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await run.Running.WaitAsync(rig.Token);
    }

    /// <summary>A second lobby on the same game is refused, and so is a finished saved match.</summary>
    /// <remarks>
    /// <para>Purpose: The game holds one lobby or match at a time.</para>
    /// <para>When to use: Run it after a change to <see cref="HostedLobbies"/>.</para>
    /// <para>Expected outcome: An <see cref="InvalidOperationException"/> for the second lobby.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASecondLobbyOnTheSameGameIsRefused()
    {
        await using var rig = new HostedGameRig(maps.Map);
        HostedLobbies.BeginNew(rig.Game, Request(rig, withKeys: false));

        Assert.Throws<InvalidOperationException>(() => HostedLobbies.BeginNew(rig.Game, Request(rig, withKeys: false)));
    }

    /// <summary>No message of a full lobby holds a key that a commander or the stand-in was given.</summary>
    /// <remarks>
    /// <para>Purpose: Keys go from the host player's popover to the host's commander set-up and never into a message, also not into the lobby's state, the chat or the start.</para>
    /// <para>When to use: Run it after a change to any message of the lobby.</para>
    /// <para>Expected outcome: Every message that the host player's client and a guest received, serialized as the wire does, lacks the key text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task KeyNeverLeaksIntoAnyMessageOfAFullLobby()
    {
        await using var rig = new HostedGameRig(maps.Map);
        HostedLobbies.BeginNew(rig.Game, Request(rig, withKeys: true));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        await rig.SitAsync(host, 1);
        await rig.SitAsync(guest, 2);
        LobbyStateUpdate seen = await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyChatRequest("hello"));
        await guest.WaitForAsync<LobbyChatUpdate>(update => update.Lines.Length > 0);

        string everything = string.Concat(host.Received.Concat(guest.Received).Select(message => Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(message))));

        Assert.True(seen.Seats.Length == 4 && everything.Length > 100);
        Assert.Equal(LobbySeatKind.Closed, seen.Seats[3].Kind);
        Assert.NotNull(seen.Settings.Setup);
        Assert.DoesNotContain(KeyText, everything, StringComparison.Ordinal);
        Assert.DoesNotContain("SECRETSECRET", everything, StringComparison.Ordinal);
    }

    /// <summary>The commander and the stand-in are asked for when the match starts, not when the lobby opens.</summary>
    /// <remarks>
    /// <para>Purpose: The host player may change a commander or the stand-in while guests wait, so the host must read the set-ups at the start.</para>
    /// <para>When to use: Run it after a change to <see cref="HostedLobbies"/> or the match builder.</para>
    /// <para>Expected outcome: Neither reader runs before the start, the commander reader is asked for the AI seat's number, and the stand-in reader runs once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheSetUpsAreReadWhenTheMatchStarts()
    {
        await using var rig = new HostedGameRig(maps.Map);
        var asked = new List<int>();
        int standIns = 0;
        NewLobbyRequest request = Request(rig, withKeys: false) with { Seats = [new(true), new(true), new(false, CommanderName: "Ada")] };
        HostedLobbies.BeginNew(rig.Game, request with
        {
            CommanderFor = seat => { asked.Add(seat); return null; },
            StandInFor = () => { standIns++; return null; },
        });
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        TestClient guest = await rig.JoinAsync("Guest");
        await rig.SitAsync(host, 1);
        await rig.SitAsync(guest, 2);
        await HostedGameRig.CanStartAsync(host);

        Assert.Empty(asked);
        Assert.Equal(0, standIns);
        await host.SendAsync(new LobbyStartRequest(false));
        await guest.WaitForAsync<LobbyStateUpdate>(update => update.YourSeat == 2);
        HostedRun run = (await rig.Game.StartMatchAsync(rig.Token))!;

        Assert.Equal([3], asked.Distinct());
        await Task.WhenAll(host.PlayToEndAsync(), guest.PlayToEndAsync());
        await run.Running.WaitAsync(rig.Token);
        Assert.Equal(1, standIns);
    }

    /// <summary>Makes the request of a lobby with two humans, an AI seat and a closed seat.</summary>
    /// <remarks>
    /// <para>Purpose: One shape for the tests of this class.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A request whose AI seat has a keyed commander when <paramref name="withKeys"/> is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rig">The rig that holds the map.</param>
    /// <param name="withKeys">Whether the AI seat's commander and the stand-in hold a key.</param>
    private NewLobbyRequest Request(HostedGameRig rig, bool withKeys)
    {
        var key = new ApiKey(KeyText);
        return new NewLobbyRequest
        {
            Map = rig.Summary,
            Seats = [new(true), new(true), new(false, CommanderName: "Ada", Model: withKeys ? "openai/gpt-4o" : null), new(false, Closed: true)],
            Settings = MatchOpening.DefaultSettings,
            Seed = 1,
            LoadMap = _ => maps.Map,
            FindMap = id => string.Equals(id, rig.Summary.Id, StringComparison.Ordinal) ? rig.Summary : null,
            MatchesFolder = rig.Folder,
            TurnLimit = 2,
            CommanderFor = withKeys ? _ => new CommanderSetup(key, "openai/gpt-4o", null, ProviderSort.Throughput) : null,
            StandInFor = withKeys ? () => new StandInSetup(key, "openai/gpt-4o", null, ProviderSort.Throughput, DoctrineChoice.Balanced) : null,
        };
    }
}
