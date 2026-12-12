using System.Text;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Tests the JSON form of protocol messages.</summary>
/// <remarks>
/// <para>Purpose: Proves the wire form and that every kind of bad input becomes a format error.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageCodecTests
{
    /// <summary>A ready request encodes to the documented JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the field names, order and the kind field.</para>
    /// <para>When to use: Run it after a change to a protocol message or the codec.</para>
    /// <para>Expected outcome: The exact documented line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReadyRequestEncodesToTheDocumentedJson()
    {
        ClientMessage message = new ReadyRequest(2, [new MoveOrder("seat1-unit1", 2)]);

        string json = Encoding.UTF8.GetString(MessageCodec.Encode(message));

        Assert.Equal("""{"kind":"ready","turnNumber":2,"orders":[{"unitId":"seat1-unit1","toCell":2}]}""", json);
    }

    /// <summary>A seat view update survives encoding and decoding.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the host message carries views and statuses intact.</para>
    /// <para>When to use: Run it after a change to a protocol message or the codec.</para>
    /// <para>Expected outcome: The same values, compared by content because arrays compare by reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SeatViewUpdateRoundTrips()
    {
        var seat = new SeatId(2);
        var view = new SeatView(seat, 3, 12, [new GameUnit("seat2-unit1", seat, 7)], [new GameUnit("seat1-unit3", new SeatId(1), 6)], 4);
        HostMessage message = new SeatViewUpdate(view, [new SeatStatus(seat, SeatKind.Human, "Player 2", SeatPhase.Ready)]);

        var decoded = Assert.IsType<SeatViewUpdate>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode(message)));

        Assert.Equal((seat, 3, 12, 4), (decoded.View.Seat, decoded.View.TurnNumber, decoded.View.CellCount, decoded.View.LastRoll));
        Assert.Equal(view.OwnUnits, decoded.View.OwnUnits);
        Assert.Equal(view.VisibleEnemyUnits, decoded.View.VisibleEnemyUnits);
        Assert.Equal(new SeatStatus(seat, SeatKind.Human, "Player 2", SeatPhase.Ready), Assert.Single(decoded.Seats));
    }

    /// <summary>Every bad line throws a format error.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a hostile client cannot crash the host with malformed input.</para>
    /// <para>When to use: Run it after a change to a protocol message or the codec.</para>
    /// <para>Expected outcome: A FormatException for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("""{"kind":"ready","turnNumber":1}""")]
    [InlineData("""{"kind":"ready","turnNumber":1,"orders":null}""")]
    [InlineData("""{"kind":"ready","turnNumber":1,"orders":[{"unitId":null,"toCell":2}]}""")]
    [InlineData("""{"kind":"explode"}""")]
    [InlineData("""{"turnNumber":1,"orders":[]}""")]
    [InlineData("""{"kind":"claimSeat","seat":"seat5"}""")]
    [InlineData("""{"kind":"claimSeat"}""")]
    [InlineData("""{"kind":"claimSeat","seat":"\ud800"}""")]
    [InlineData("null")]
    [InlineData("xx")]
    public void BadLineThrowsFormatException(string json) =>
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes(json)));

    /// <summary>Bytes that are not UTF-8 throw a format error.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that text the JSON reader cannot convert is refused like any other bad line.</para>
    /// <para>When to use: Run it after a change to a protocol message or the codec.</para>
    /// <para>Expected outcome: A FormatException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InvalidUtf8ThrowsFormatException()
    {
        byte[] line = [.. "{\"kind\":\"claimSeat\",\"seat\":\""u8, 0xFF, .. "\"}"u8];

        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(line));
    }
}
