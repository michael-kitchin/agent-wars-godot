using System.Text;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Checks the wire form of the goodbye, the leave and the heartbeat messages.</summary>
/// <remarks>
/// <para>Purpose: A client and a host of one version must read each other's last words and pings, and the kinds must not clash within a family.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HeartbeatMessageCodecTests
{
    /// <summary>Each goodbye reason round trips under the kind goodbye.</summary>
    [Fact]
    public void EveryGoodbyeReasonRoundTrips()
    {
        foreach (GoodbyeReason reason in Enum.GetValues<GoodbyeReason>())
        {
            byte[] line = MessageCodec.Encode<HostMessage>(new Goodbye(reason));

            Assert.Contains("\"kind\":\"goodbye\"", Encoding.UTF8.GetString(line), StringComparison.Ordinal);
            Assert.Equal(new Goodbye(reason), MessageCodec.Decode<HostMessage>(line));
        }
    }

    /// <summary>The goodbye for an error on the host is written as hostFailed.</summary>
    [Fact]
    public void AHostFailedGoodbyeIsWrittenByItsName()
    {
        byte[] line = MessageCodec.Encode<HostMessage>(new Goodbye(GoodbyeReason.HostFailed));

        Assert.Contains("\"reason\":\"hostFailed\"", Encoding.UTF8.GetString(line), StringComparison.Ordinal);
        Assert.Equal(new Goodbye(GoodbyeReason.HostFailed), MessageCodec.Decode<HostMessage>(line));
    }

    /// <summary>The same kind name is a ping in both families and each family decodes its own.</summary>
    [Fact]
    public void APingAndAPongRoundTripInBothFamilies()
    {
        Assert.Equal(new HostPing(3), MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(new HostPing(3))));
        Assert.Equal(new HostPong(4), MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(new HostPong(4))));
        Assert.Equal(new ClientPing(5), MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new ClientPing(5))));
        Assert.Equal(new ClientPong(6), MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new ClientPong(6))));
    }

    /// <summary>The leave notice has no fields.</summary>
    [Fact]
    public void ALeaveNoticeRoundTrips() =>
        Assert.Equal(new LeaveRequest(), MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new LeaveRequest())));

    /// <summary>A goodbye with a reason that does not exist is not a message.</summary>
    [Fact]
    public void AGoodbyeWithAnUnknownReasonIsUnreadable() =>
        Assert.Throws<FormatException>(() => MessageCodec.Decode<HostMessage>(Encoding.UTF8.GetBytes("{\"kind\":\"goodbye\",\"reason\":\"vanished\"}")));
}
