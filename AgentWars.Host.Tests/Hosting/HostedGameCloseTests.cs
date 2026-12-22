using AgentWars.Host.Hosting;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Hosting;

/// <summary>Tests of what a connection hears when it reaches a hosted game that is closing or closed.</summary>
/// <remarks>
/// <para>Purpose: Proves that a guest whose sign-in finished, but whom no stage had taken when the game closed, is sent the game's goodbye before it is disconnected.</para>
/// <para>When to use: Run them after a change to the hosted game's close, its attach or the stage that follows a closed game.</para>
/// <para>Expected outcome: Every test uses a scripted transport and waits for conditions, never for a duration.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostedGameCloseTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>A connection that reaches a closed game is sent the goodbye of a game that a player hosted.</summary>
    [Fact]
    public async Task ATransportThatReachesAClosedGameHearsTheGoodbye()
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HHA"));
        await rig.Game.CloseAsync();
        var transport = new ScriptedTransport<HostMessage, ClientMessage>();

        await Assert.ThrowsAnyAsync<Exception>(() => rig.Game.AttachAsync(transport, rig.Token));

        await Waiting.UntilAsync(() => transport.Disposed, "the transport to be disposed");
        Assert.Equal(new Goodbye(GoodbyeReason.HostLeft), Assert.Single(transport.Sent));
    }

    /// <summary>A connection that reaches the closed game of a dedicated host hears that the host stopped.</summary>
    [Fact]
    public async Task ATransportThatReachesAClosedDedicatedGameHearsThatTheHostStopped()
    {
        await using var rig = new HostedGameRig(maps.Map);
        rig.Game.BeginLobby(rig.Lobby("HHA", dedicated: true));
        await rig.Game.CloseAsync();
        var transport = new ScriptedTransport<HostMessage, ClientMessage>();

        await Assert.ThrowsAnyAsync<Exception>(() => rig.Game.AttachAsync(transport, rig.Token));

        await Waiting.UntilAsync(() => transport.Disposed, "the transport to be disposed");
        Assert.Equal(new Goodbye(GoodbyeReason.HostStopped), Assert.Single(transport.Sent));
    }

    /// <summary>A connection that waits for a stage when the close comes is sent the goodbye.</summary>
    [Fact]
    public async Task AnAttachThatWaitsWhenTheCloseComesHearsTheGoodbye()
    {
        await using var rig = new HostedGameRig(maps.Map);
        var transport = new ScriptedTransport<HostMessage, ClientMessage>();
        Task attach = rig.Game.AttachAsync(transport, rig.Token);

        await rig.Game.CloseAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => attach);
        Assert.True(transport.Disposed);
        Assert.Equal(new Goodbye(GoodbyeReason.HostLeft), Assert.Single(transport.Sent));
    }

    /// <summary>The host player's own client that is cancelled while it waits is not sent a goodbye.</summary>
    [Fact]
    public async Task ALocalAttachThatIsCancelledSaysNothing()
    {
        await using var rig = new HostedGameRig(maps.Map);
        var transport = new ScriptedTransport<HostMessage, ClientMessage>();
        using var cancel = new CancellationTokenSource();
        Task attach = rig.Game.AttachAsync(transport, cancel.Token, local: true);

        await cancel.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => attach);
        Assert.True(transport.Disposed);
        Assert.Empty(transport.Sent);
    }
}
