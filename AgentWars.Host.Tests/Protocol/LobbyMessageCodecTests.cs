using System.Text;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Tests the wire form of the lobby's messages.</summary>
/// <remarks>
/// <para>Purpose: Each lobby request and update must encode with its documented tag and decode to an equal value, and a tag that is not known must be unreadable.</para>
/// <para>When to use: Run it after a change to a lobby message or to the codec.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyMessageCodecTests
{
    /// <summary>Every lobby request, each with a value for each field.</summary>
    public static TheoryData<ClientMessage, string> Requests => new()
    {
        { new LobbyTakeSeatRequest(2), "lobbyTakeSeat" },
        { new LobbyLeaveSeatRequest(), "lobbyLeaveSeat" },
        { new LobbyHomeRequest(0, "a3"), "lobbyHome" },
        { new LobbyNameRequest("Halyard"), "lobbyName" },
        { new LobbyChatRequest("hello"), "lobbyChat" },
        { new LobbyStartRequest(true), "lobbyStart" },
        { new LobbyMapRequest("south_asia", true), "lobbyMap" },
        { new LobbySeatKindRequest(3, LobbySeatKind.Closed, false), "lobbySeatKind" },
        { new LobbyCommanderRequest(2, "Ada", "some/model"), "lobbyCommander" },
        { new LobbyOpenRequest(true), "lobbyOpen" },
    };

    /// <summary>A lobby request carries its tag and comes back equal.</summary>
    [Theory]
    [MemberData(nameof(Requests))]
    public void ALobbyRequestRoundTrips(ClientMessage message, string tag)
    {
        byte[] bytes = MessageCodec.Encode(message);

        Assert.Equal(message, MessageCodec.Decode<ClientMessage>(bytes));
        Assert.Contains($"\"kind\":\"{tag}\"", Encoding.UTF8.GetString(bytes), StringComparison.Ordinal);
    }

    /// <summary>The lobby's state and chat come back equal, with the reasons by name.</summary>
    [Fact]
    public void TheLobbyStateAndChatRoundTrip()
    {
        var settings = new LobbySettings(5, AgentWars.Core.State.PlayerDrops.StandingOrders, AgentWars.Core.State.PauseOnDisconnect.AnyMatch, AgentWars.Core.State.KnockedOutSee.OwnView, 50, AgentWars.Core.Battles.HumanBattles.Every) { KnockedOutMayMessage = true, RevealDirectMessages = true };
        var seat = new LobbySeat(1, LobbySeatKind.Human, "Halyard", PlayerPresence.Away, "a1", string.Empty, null, false, true, false);
        var state = new LobbyStateUpdate("western_europe", [seat], settings, true, [new StartReason(StartReasonCode.PlayerAway, 1, "Halyard")], false, false, true, false, true, false, 1);
        var chat = new LobbyChatUpdate(true, [new LobbyChatLine("Halyard", "hi")]);

        byte[] stateBytes = MessageCodec.Encode<HostMessage>(state);
        byte[] chatBytes = MessageCodec.Encode<HostMessage>(chat);

        Assert.Contains("\"kind\":\"lobbyState\"", Encoding.UTF8.GetString(stateBytes), StringComparison.Ordinal);
        Assert.Contains("playerAway", Encoding.UTF8.GetString(stateBytes), StringComparison.OrdinalIgnoreCase);
        LobbyStateUpdate back = Assert.IsType<LobbyStateUpdate>(MessageCodec.Decode<HostMessage>(stateBytes));
        Assert.Equal(state.Settings, back.Settings);
        Assert.True(back.Settings.RevealDirectMessages && back.Settings.KnockedOutMayMessage);
        Assert.Equal(state.Seats[0], back.Seats[0]);
        Assert.Equal(state.StartWaits[0], back.StartWaits[0]);
        LobbyChatUpdate backChat = Assert.IsType<LobbyChatUpdate>(MessageCodec.Decode<HostMessage>(chatBytes));
        Assert.Equal("hi", Assert.Single(backChat.Lines).Text);
    }

    /// <summary>A lobby tag that this build does not know is unreadable.</summary>
    [Fact]
    public void AnUnknownLobbyTagIsUnreadable() =>
        Assert.ThrowsAny<Exception>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes("""{"kind":"lobbyTeleport"}""")));
}
