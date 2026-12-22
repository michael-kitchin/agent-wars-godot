using AgentWars.Host.Hosting;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Hosting;

/// <summary>Tests of the stage that takes no connection after a game ended.</summary>
/// <remarks>
/// <para>Purpose: Proves that the stage says the reason that it was made with, which is how a failed match tells a late connection that an error ended it.</para>
/// <para>When to use: Run them after a change to the closed stage or the late goodbye.</para>
/// <para>Expected outcome: One goodbye with the reason, then the transport is disposed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ClosedSinkTests
{
    /// <summary>A failed match's stage tells a late connection that an error on the host ended it.</summary>
    [Fact]
    public async Task AFailedMatchSaysHostFailed()
    {
        var transport = new ScriptedTransport<HostMessage, ClientMessage>();

        bool handled = await new ClosedSink(GoodbyeReason.HostFailed).TryAttachAsync(transport, CancellationToken.None);

        Assert.True(handled);
        Assert.True(transport.Disposed);
        Assert.Equal(new Goodbye(GoodbyeReason.HostFailed), Assert.Single(transport.Sent));
    }

    /// <summary>The closed stage sends one goodbye with its reason and disposes the transport.</summary>
    [Fact]
    public async Task ASinkSaysItsReasonOnceAndDisposesTheTransport()
    {
        var transport = new ScriptedTransport<HostMessage, ClientMessage>();

        bool handled = await new ClosedSink(GoodbyeReason.HostLeft).TryAttachAsync(transport, CancellationToken.None);

        Assert.True(handled);
        Assert.True(transport.Disposed);
        Assert.Equal(new Goodbye(GoodbyeReason.HostLeft), Assert.Single(transport.Sent));
    }
}
