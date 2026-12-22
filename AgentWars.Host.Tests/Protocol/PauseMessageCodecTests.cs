using System.Collections.Immutable;
using System.Text;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Checks that the pause message and its two requests survive the codec.</summary>
public sealed class PauseMessageCodecTests
{
    /// <summary>The pause message and the two requests survive the codec under their names.</summary>
    [Fact]
    public void ThePauseMessagesRoundTrip()
    {
        var update = new PauseUpdate(true, PauseCause.WaitingForSeats, [new SeatId(2)], true, new DateTimeOffset(2026, 12, 19, 8, 0, 0, TimeSpan.Zero), false, false);

        var read = Assert.IsType<PauseUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(update)));

        Assert.Equal(ImmutableArray.Create(new SeatId(2)), read.Seats);
        Assert.Equal(update.Since, read.Since);
        Assert.Contains("\"kind\":\"matchPause\"", Encoding.UTF8.GetString(MessageCodec.Encode<HostMessage>(update)), StringComparison.Ordinal);
        Assert.Equal(new AnswerDropRequest(new SeatId(2), DropAnswer.Wait), MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new AnswerDropRequest(new SeatId(2), DropAnswer.Wait))));
        Assert.Equal(new WaitForPlayerRequest(new SeatId(1), true), MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(new WaitForPlayerRequest(new SeatId(1), true))));
    }

    /// <summary>An answer with no seat is unreadable.</summary>
    [Fact]
    public void AnIncompleteAnswerIsUnreadable() =>
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes("{\"kind\":\"answerDrop\",\"answer\":\"wait\"}")));
}
