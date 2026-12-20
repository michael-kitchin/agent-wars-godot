using AgentWars.Core.Seats;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Tests.Orders;

/// <summary>Tests which drafted orders survive a new view.</summary>
/// <remarks>
/// <para>Purpose: A player who rejoins keeps the drafts of the same seat in the same turn and nothing else, so that no order reaches a seat or a turn that it was not made for.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DraftKeepingTests
{
    /// <summary>The same seat in the same turn keeps its drafts, as after a reconnection.</summary>
    [Fact]
    public void SameSeatInTheSameTurnKeepsTheDrafts()
    {
        Assert.True(DraftKeeping.Keeps(7, new SeatId(2), 7, new SeatId(2)));
    }

    /// <summary>A new turn starts with no drafts.</summary>
    [Fact]
    public void AnotherTurnDropsTheDrafts()
    {
        Assert.False(DraftKeeping.Keeps(7, new SeatId(2), 8, new SeatId(2)));
    }

    /// <summary>Another seat in the same turn does not inherit the drafts of the first.</summary>
    [Fact]
    public void AnotherSeatDropsTheDraftsEvenInTheSameTurn()
    {
        Assert.False(DraftKeeping.Keeps(7, new SeatId(2), 7, new SeatId(3)));
        Assert.False(DraftKeeping.Keeps(7, null, 7, new SeatId(3)));
    }

    /// <summary>The first view and an observer's view keep nothing.</summary>
    [Fact]
    public void TheFirstViewAndAnObserverKeepNothing()
    {
        Assert.False(DraftKeeping.Keeps(null, null, 1, new SeatId(1)));
        Assert.False(DraftKeeping.Keeps(7, new SeatId(2), 7, null));
        Assert.False(DraftKeeping.Keeps(7, null, 7, null));
    }
}
