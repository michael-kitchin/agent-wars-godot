using System.Collections.Immutable;
using System.Text;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Orders;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Checks the wire form of the messages that belong to the clocks.</summary>
/// <remarks>
/// <para>Purpose: A client and a host of one version must read each other's clock messages, and a message that is not whole must be refused.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ClockMessageCodecTests
{
    /// <summary>The messages of the host round trip under their kinds.</summary>
    [Fact]
    public void TheHostsClockMessagesRoundTrip()
    {
        HostMessage[] messages =
        [
            new ClockUpdate(ClockKind.Beat, 30_000, 12_500, true),
            new SendNow(ClockKind.Turn, 4),
            new OrdersDropped(ClockKind.Beat, ["One order was dropped."]),
        ];

        foreach (HostMessage message in messages)
        {
            HostMessage read = MessageCodec.Decode<HostMessage>(MessageCodec.Encode(message));
            Assert.Equal(message.GetType(), read.GetType());
        }

        Assert.Equal(new ClockUpdate(ClockKind.Offer, 1, 1, false), MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(new ClockUpdate(ClockKind.Offer, 1, 1, false))));
        Assert.Contains("\"kind\":\"sendNow\"", Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(new SendNow(ClockKind.Turn, 4))), StringComparison.Ordinal);
        var dropped = Assert.IsType<OrdersDropped>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(new OrdersDropped(ClockKind.Turn, ["a", "b"]))));
        Assert.Equal(ImmutableArray.Create("a", "b"), dropped.Problems);
    }

    /// <summary>The requests of the client round trip under their kinds.</summary>
    [Fact]
    public void TheClientsClockRequestsRoundTrip()
    {
        Assert.Equal(new PlaybackFinishedRequest(3), MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new PlaybackFinishedRequest(3))));
        Assert.IsType<TimedReadyRequest>(MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new TimedReadyRequest(3, OrderSet.Empty))));
        Assert.IsType<TimedBeatReadyRequest>(MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new TimedBeatReadyRequest(2, BeatOrders.None))));
    }

    /// <summary>A clock message with a missing field or an unknown kind of clock is not a message.</summary>
    [Fact]
    public void AnIncompleteClockMessageIsUnreadable()
    {
        Assert.Throws<FormatException>(() => MessageCodec.Decode<HostMessage>(Encoding.UTF8.GetBytes("{\"kind\":\"clock\",\"clock\":\"turn\"}")));
        Assert.Throws<FormatException>(() => MessageCodec.Decode<HostMessage>(Encoding.UTF8.GetBytes("{\"kind\":\"sendNow\",\"clock\":\"week\",\"number\":1}")));
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes("{\"kind\":\"playbackFinished\"}")));
    }
}
