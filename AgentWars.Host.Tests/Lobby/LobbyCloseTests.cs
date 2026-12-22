using AgentWars.Core.Tests.Support;
using AgentWars.Host.Connections;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Lobby;

/// <summary>Tests that a lobby's close reaches a client that attached after its loop stopped.</summary>
/// <remarks>
/// <para>Purpose: A player who joins just as the host leaves is attached to the lobby's queue, but the lobby's loop never read the attach. The close must still start that connection, so its goodbye is written before the connection is let go.</para>
/// <para>When to use: Runs with the host tests. The lobby's loop never runs, so the attach always waits in the queue, whatever the machine's speed.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyCloseTests
{
    /// <summary>A client whose attach the loop never read still reads its goodbye.</summary>
    [Fact]
    public async Task AClientThatAttachedLateStillReadsItsGoodbye()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var content = new LobbyContent(LobbyHarness.Map, LobbyHarness.Specs("HH"), new LobbySettings(null, AgentWars.Core.State.PlayerDrops.StandingOrders, AgentWars.Core.State.PauseOnDisconnect.AnyMatch, AgentWars.Core.State.KnockedOutSee.OwnView, 50, AgentWars.Core.Battles.HumanBattles.Every), false, false);
        var session = new LobbySession(content, new PlayerRegister(), new ManualTimeProvider());
        InProcessConnection connection = InProcessConnection.Create();
        await session.AttachAsync(connection.HostEnd, cancellation.Token);
        var guest = new TestClient(connection.ClientEnd, cancellation.Token);

        await session.CloseClientsAsync(GoodbyeReason.HostLeft);

        await guest.Closed.WaitAsync(cancellation.Token);
        Assert.Equal(GoodbyeReason.HostLeft, Assert.Single(guest.Received.OfType<Goodbye>()).Reason);
        await guest.DisposeAsync();
    }
}
