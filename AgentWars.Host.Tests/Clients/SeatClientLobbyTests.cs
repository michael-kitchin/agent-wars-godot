using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Battles;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Clients;
using AgentWars.Host.Commanders;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Checks what a client of a lobby sends, reads and refuses.</summary>
/// <remarks>
/// <para>Purpose: The lobby requests and the host's controls must reach the host as the messages that the host reads, the lobby, pause, players and commander messages must reach the screen as updates, and a host that sends too much, too many lists or too fast must not hurt the client.</para>
/// <para>When to use: Runs with the host tests. Every wait is for a condition.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatClientLobbyTests
{
    /// <summary>Each lobby request sends its own message.</summary>
    [Fact]
    public async Task EachLobbyRequestSendsItsMessage()
    {
        var transport = new ScriptedTransport<ClientMessage, HostMessage>();
        await using var client = new SeatClient(transport, new ManualTimeProvider());
        LobbySettings settings = Settings();

        await client.Lobby.TakeSeatAsync(2);
        await client.Lobby.LeaveSeatAsync();
        await client.Lobby.PickHomeAsync(2, "home");
        await client.Lobby.RenameAsync("Ada");
        await client.Lobby.ChatAsync("hi");
        await client.Lobby.StartAsync(true);
        await client.Lobby.PickMapAsync("global", true);
        await client.Lobby.SetSeatKindAsync(3, LobbySeatKind.Ai, true);
        await client.Lobby.SetCommanderAsync(3, "Bot", "model");
        await client.Lobby.SetOptionsAsync(settings);
        await client.Lobby.OpenAsync(true);

        Assert.Equal(
            [
                new LobbyTakeSeatRequest(2),
                new LobbyLeaveSeatRequest(),
                new LobbyHomeRequest(2, "home"),
                new LobbyNameRequest("Ada"),
                new LobbyChatRequest("hi"),
                new LobbyStartRequest(true),
                new LobbyMapRequest("global", true),
                new LobbySeatKindRequest(3, LobbySeatKind.Ai, true),
                new LobbyCommanderRequest(3, "Bot", "model"),
                new LobbyOptionsRequest(settings),
                new LobbyOpenRequest(true),
            ],
            transport.Sent.ToArray());
    }

    /// <summary>The host's controls send their own messages.</summary>
    [Fact]
    public async Task EachControlSendsItsMessage()
    {
        var transport = new ScriptedTransport<ClientMessage, HostMessage>();
        await using var client = new SeatClient(transport, new ManualTimeProvider());
        var seat = new SeatId(2);

        await client.Controls.RemovePlayerAsync(seat);
        await client.Controls.ReleaseSeatAsync(seat);
        await client.Controls.HandSeatToAiAsync(seat);
        await client.Controls.AnswerDropAsync(seat, DropAnswer.StandingOrders);
        await client.Controls.WaitForPlayerAsync(seat, true);

        Assert.Equal(
            [
                new RemovePlayerRequest(seat),
                new ReleaseSeatRequest(seat),
                new HandSeatToAiRequest(seat),
                new AnswerDropRequest(seat, DropAnswer.StandingOrders),
                new WaitForPlayerRequest(seat, true),
            ],
            transport.Sent.ToArray());
    }

    /// <summary>The lobby, pause, players, chat, start and status messages reach the screen as updates.</summary>
    [Fact]
    public async Task TheNewMessagesReachTheScreenAsUpdates()
    {
        var transport = new ScriptedTransport<ClientMessage, HostMessage>();
        await using var client = new SeatClient(transport, new ManualTimeProvider());
        LobbyStateUpdate lobby = Lobby();
        var pause = new PauseUpdate(true, PauseCause.WaitingForSeats, [new SeatId(2)], true, null, false, false);
        var players = new PlayersUpdate([new PlayerRow(new SeatId(1), "Ada", PlayerPresence.Connected, false, false, 12)], true, false);
        var chat = new LobbyChatUpdate(false, [new LobbyChatLine("Ada", "hi")]);
        var status = new CommanderStatusUpdate([new CommanderStatusRow(new SeatId(2), CommanderState.Ready, true, false, 0.5, 3, 100)]);

        foreach (HostMessage message in new HostMessage[] { lobby, chat, new MatchStarting("global", 2), pause, players, status })
        {
            transport.Feed(message);
        }

        Assert.Equal(new LobbyChanged(lobby), await NextAsync(client));
        Assert.Equal(new LobbyChatArrived(false, chat.Lines), await NextAsync(client));
        Assert.Equal(new MatchStarted("global", 2), await NextAsync(client));
        Assert.Equal(new PauseChanged(pause), await NextAsync(client));
        Assert.Equal(new PlayersChanged(players), await NextAsync(client));
        Assert.Equal(new CommanderStatusArrived(status.Rows), await NextAsync(client));
    }

    /// <summary>A message whose list is too long or missing is not handed on, and the client goes on reading.</summary>
    [Fact]
    public async Task AMessageWithAHostileListIsRefusedAndTheClientGoesOn()
    {
        var transport = new ScriptedTransport<ClientMessage, HostMessage>();
        await using var client = new SeatClient(transport, new ManualTimeProvider());
        LobbyStateUpdate tooMany = Lobby() with { Seats = [.. Enumerable.Repeat(Seat(1), HostMessageLimits.MaxSeats + 1)] };
        LobbyStateUpdate missing = Lobby() with { Seats = default };
        var longChat = new LobbyChatUpdate(false, [.. Enumerable.Repeat(new LobbyChatLine("Ada", "hi"), HostMessageLimits.MaxChatLines + 1)]);
        var longText = new LobbyChatUpdate(false, [new LobbyChatLine("Ada", new string('x', HostMessageLimits.MaxTextLength + 1))]);

        foreach (HostMessage message in new HostMessage[] { tooMany, missing, longChat, longText, new MatchStarting("global", 1) })
        {
            transport.Feed(message);
        }

        Assert.Equal(new MatchStarted("global", 1), await NextAsync(client));
        Assert.False(client.TryRead(out _));
    }

    /// <summary>A host that keeps sending what no screen could show loses its client, which closes without an error.</summary>
    [Fact]
    public async Task AHostThatKeepsSendingTooMuchEndsTheConnection()
    {
        var transport = new ScriptedTransport<ClientMessage, HostMessage>();
        await using var client = new SeatClient(transport, new ManualTimeProvider());
        LobbyStateUpdate tooMany = Lobby() with { Seats = [.. Enumerable.Repeat(Seat(1), HostMessageLimits.MaxSeats + 1)] };

        for (int count = 0; count < 16; count++)
        {
            transport.Feed(tooMany);
        }

        await client.Closed;
        Assert.IsType<ConnectionClosed>(await NextAsync(client));
    }

    /// <summary>A message that is cut short or is not what the host should send never closes the process: the client just ends.</summary>
    [Fact]
    public async Task ABadMessageEndsOnlyTheConnection()
    {
        var transport = new ScriptedTransport<ClientMessage, HostMessage>();
        await using var client = new SeatClient(transport, new ManualTimeProvider());

        transport.Feed(new SeatViewUpdate(null!, []));

        await client.Closed;
        Assert.IsType<ConnectionClosed>(await NextAsync(client));
    }

    /// <summary>A client that falls far behind stops reading and goes on when the screen takes updates.</summary>
    [Fact]
    public async Task AClientFarBehindStopsReadingAndGoesOnWhenTheScreenCatchesUp()
    {
        var transport = new ScriptedTransport<ClientMessage, HostMessage>();
        await using var client = new SeatClient(transport, new ManualTimeProvider());
        var chat = new LobbyChatUpdate(false, [new LobbyChatLine("Ada", "hi")]);
        for (int count = 0; count < UpdateBacklog.MaxUpdates + 50; count++)
        {
            transport.Feed(chat);
        }

        await Waiting.UntilAsync(() => transport.PendingCount <= 50, "the client to read up to the limit");
        Assert.Equal(50, transport.PendingCount);

        for (int count = 0; count < 100; count++)
        {
            Assert.True(client.TryRead(out _));
        }

        await Waiting.UntilAsync(() => transport.PendingCount == 0, "the client to read the rest");
        int taken = 100;
        while (client.TryRead(out _))
        {
            taken++;
        }

        Assert.Equal(UpdateBacklog.MaxUpdates + 50, taken);
    }

    /// <summary>The tap sees each update before the screen does.</summary>
    [Fact]
    public async Task TheTapSeesEveryUpdate()
    {
        var transport = new ScriptedTransport<ClientMessage, HostMessage>();
        var seen = new List<ClientUpdate>();
        await using var client = new SeatClient(transport, new ManualTimeProvider(), update =>
        {
            lock (seen)
            {
                seen.Add(update);
            }
        });

        transport.Feed(new Goodbye(GoodbyeReason.Removed));
        transport.EndInput();
        await client.Closed;

        lock (seen)
        {
            Assert.Equal<ClientUpdate>([new GoodbyeArrived(GoodbyeReason.Removed), new ConnectionClosed()], seen);
        }
    }

    /// <summary>Disposing twice is harmless.</summary>
    [Fact]
    public async Task DisposingTwiceIsHarmless()
    {
        var client = new SeatClient(new ScriptedTransport<ClientMessage, HostMessage>(), new ManualTimeProvider());

        await client.DisposeAsync();
        await client.DisposeAsync();

        Assert.True(client.Closed.IsCompleted);
    }

    /// <summary>Makes the options of a lobby.</summary>
    /// <remarks>
    /// <para>Purpose: A value for the requests.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: Options that the host offers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static LobbySettings Settings() => new(5, PlayerDrops.AskHost, PauseOnDisconnect.AnyMatch, KnockedOutSee.OwnView, null, HumanBattles.Off);

    /// <summary>Makes a seat row.</summary>
    /// <remarks>
    /// <para>Purpose: A value for the lobby message.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: An open human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The seat number.</param>
    private static LobbySeat Seat(int number) => new(number, LobbySeatKind.Human, null, PlayerPresence.Open, null, "Commander", null, false, false, false);

    /// <summary>Makes a lobby message.</summary>
    /// <remarks>
    /// <para>Purpose: A value for the tests.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A state with two seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static LobbyStateUpdate Lobby() => new("global", [Seat(1), Seat(2)], Settings(), true, [], true, false, true, true, false, false, 1);

    /// <summary>Waits for the next update of a client.</summary>
    /// <remarks>
    /// <para>Purpose: Updates arrive from a task of the client, and a test waits for one.</para>
    /// <para>When to use: After something that must produce an update.</para>
    /// <para>Expected outcome: The oldest update.</para>
    /// <para>Exceptions: An assertion failure after five minutes.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    private static async Task<ClientUpdate> NextAsync(SeatClient client)
    {
        ClientUpdate? update = null;
        await Waiting.UntilAsync(() => client.TryRead(out update), "an update");
        return update!;
    }
}
