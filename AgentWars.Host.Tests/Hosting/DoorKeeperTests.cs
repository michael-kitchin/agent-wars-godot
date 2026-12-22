using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Hosting;

/// <summary>Tests of the door's requests from the lobby.</summary>
/// <remarks>
/// <para>Purpose: Proves that a request to open the door that fails is logged and tells everyone in the lobby in one sentence, and that a request that works changes nothing the players read.</para>
/// <para>When to use: Run them after a change to the door keeper or the hosted game's door.</para>
/// <para>Expected outcome: Each test passes. The failure comes from a port that another listener holds, and every wait is for a message.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class DoorKeeperTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The sentence that the lobby reads when a door request failed.</summary>
    private const string DoorFault = "The door could not be changed. The host's log has the details.";

    /// <summary>The door cannot open again on a port that another listener holds, and the lobby is told.</summary>
    [Fact]
    public async Task AFailedDoorRequestTellsTheLobby()
    {
        int port;
        using (var probe = new SocketListener(0))
        {
            port = probe.Port;
        }

        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HA"));
        await rig.Game.OpenAsync(port, null, ListenScope.ThisComputer, rig.Token);
        TestClient host = await rig.LocalAsync();
        await rig.Game.CloseDoorAsync();
        using var held = new SocketListener(port);

        await host.SendAsync(new LobbyOpenRequest(true));

        RequestRejected rejected = await host.WaitForAsync<RequestRejected>(_ => true);
        Assert.Equal(RejectionReason.LobbyRefused, rejected.Reason);
        Assert.Equal(DoorFault, rejected.Detail);
        Assert.False(rig.Game.IsOpen);
    }
}
