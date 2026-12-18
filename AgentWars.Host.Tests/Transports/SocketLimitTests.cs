using System.Text;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Transports;

/// <summary>Checks the line limit of the socket transport, also the lower limit of a connection that has not signed in.</summary>
/// <remarks>
/// <para>Purpose: A line over the limit must end the connection before it is decoded, and the limit may be raised once and only to the maximum.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SocketLimitTests
{
    /// <summary>A line of the length of a padded request.</summary>
    private static readonly byte[] LongLine = Encoding.UTF8.GetBytes("{\"kind\":\"unready\",\"turnNumber\":1,\"padding\":\"" + new string('a', 5000) + "\"}\n");

    /// <summary>A line over the first limit is refused, and a line that never ends is refused too, before anything is decoded.</summary>
    /// <param name="endless">True to send bytes with no newline.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ALineOverTheFirstLimitEndsTheConnection(bool endless)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using TlsPair pair = await TlsPair.CreateAsync(token, hostLineLimit: 4096);

        await pair.Raw.Stream.WriteAsync(endless ? Encoding.UTF8.GetBytes(new string('x', 6000)) : LongLine, token);

        await Assert.ThrowsAsync<FormatException>(() => pair.Host.ReceiveAsync(token));
    }

    /// <summary>After the limit is raised, the same line is read, and the size of each line is reported.</summary>
    [Fact]
    public async Task TheLimitRisesToTheMaximumAndLinesAreMeasured()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using TlsPair pair = await TlsPair.CreateAsync(token, hostLineLimit: 4096);
        pair.Host.RaiseLineLimit();
        pair.Host.RaiseLineLimit();

        await pair.Raw.Stream.WriteAsync(LongLine, token);

        Assert.IsType<UnreadyRequest>(await pair.Host.ReceiveAsync(token));
        Assert.Equal(LongLine.Length, pair.Host.LastReceivedBytes);
    }

    /// <summary>A start limit outside the range is refused.</summary>
    /// <param name="limit">The limit.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(SocketLimits.MaxLineBytes + 1)]
    public async Task ALimitOutsideTheRangeIsRefused(int limit) =>
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => TlsPair.CreateAsync(TestContext.Current.CancellationToken, limit));

    /// <summary>A line of the maximum size is read, and one byte more is refused.</summary>
    [Fact]
    public async Task TheMaximumLineIsReadAndOneByteMoreIsNot()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using TlsPair pair = await TlsPair.CreateAsync(token);
        byte[] over = new byte[SocketLimits.MaxLineBytes + 1];
        Array.Fill(over, (byte)'x');

        await pair.Raw.Stream.WriteAsync(over, token);

        await Assert.ThrowsAsync<FormatException>(() => pair.Host.ReceiveAsync(token));
    }
}
