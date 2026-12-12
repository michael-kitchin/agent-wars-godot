using AgentWars.Core.Seats;

namespace AgentWars.Core.Tests.Seats;

/// <summary>Tests how seat lists are made and searched.</summary>
/// <remarks>
/// <para>Purpose: Proves the seat count limits and the numbering.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatListTests
{
    /// <summary>One seat or five seats is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the seat count limits.</para>
    /// <para>When to use: Run it after a change to the seat list.</para>
    /// <para>Expected outcome: An ArgumentException.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void WrongSeatCountThrows(int count) =>
        Assert.Throws<ArgumentException>(() => SeatList.Create(Enumerable.Repeat(SeatKind.Human, count)));

    /// <summary>Two to six seats are numbered from 1 with nicknames.</summary>
    /// <remarks>
    /// <para>Purpose: Proves numbering, nicknames and kinds.</para>
    /// <para>When to use: Run it after a change to the seat list.</para>
    /// <para>Expected outcome: Seats seat1 to seatN in the order given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void ValidCountsAreNumberedFromOne(int count)
    {
        SeatList list = SeatList.Create(Enumerable.Repeat(SeatKind.Ai, count - 1).Prepend(SeatKind.Human));

        Assert.Equal(Enumerable.Range(1, count).Select(n => $"seat{n}"), list.Seats.Select(seat => seat.Id.ToString()));
        Assert.Equal("Player 1", list.Seats[0].Nickname);
        Assert.Equal(SeatKind.Human, list.Seats[0].Kind);
        Assert.Equal(SeatKind.Ai, list.Seats[^1].Kind);
    }

    /// <summary>Find returns null for a seat that is not in the match.</summary>
    /// <remarks>
    /// <para>Purpose: Proves unknown seats are reported, not thrown.</para>
    /// <para>When to use: Run it after a change to the seat list.</para>
    /// <para>Expected outcome: Null for seat3 in a two-seat match, and the seat for seat2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FindReturnsNullForMissingSeat()
    {
        SeatList list = SeatList.Create(SeatKind.Human, SeatKind.Ai);

        Assert.Null(list.Find(new SeatId(3)));
        Assert.Equal(SeatKind.Ai, list.Find(new SeatId(2))?.Kind);
    }
}
