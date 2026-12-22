using AgentWars.Core.Tests.Support;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks that the last messages of a connection go out while it is flushed.</summary>
/// <remarks>
/// <para>Purpose: The host flushes a connection at the end of a match and when it closes. A heartbeat's ping that comes while the writer still sends must not cut the connection off, or the client never reads its last view or its goodbye.</para>
/// <para>When to use: Runs with the host tests. The writer is held by the transport, so no wait depends on the machine's speed, and the clock moves by hand.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ClientConnectionFlushTests
{
    /// <summary>A ping during a flush is dropped, and the goodbye that waits is still written.</summary>
    [Fact]
    public async Task APingDuringAFlushLeavesTheGoodbyeToGoOut()
    {
        var clock = new ManualTimeProvider();
        var held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var transport = new ScriptedTransport<HostMessage, ClientMessage> { HeldSends = held.Task };
        await using var connection = new ClientConnection(transport, _ => Task.CompletedTask, clock);
        connection.Start();
        connection.Send(new HostPing(1));
        await WaitUntilAsync(() => transport.WaitingSends >= 1);
        connection.Send(new Goodbye(GoodbyeReason.MatchOver));

        Task flushed = connection.FlushAsync(clock, TestContext.Current.CancellationToken);
        connection.Send(new HostPing(2));
        held.SetResult();
        transport.EndInput();
        await flushed.WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(GoodbyeReason.MatchOver, Assert.Single(transport.Sent.OfType<Goodbye>()).Reason);
        Assert.Equal([1L], transport.Sent.OfType<HostPing>().Select(ping => ping.Sequence));
    }

    /// <summary>Waits until a condition holds, or fails after two minutes.</summary>
    /// <param name="condition">The condition.</param>
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        DateTime limit = DateTime.UtcNow.AddMinutes(2);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < limit, "The condition did not come true.");
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }
}
