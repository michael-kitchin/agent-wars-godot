using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.State;

/// <summary>Tests the owner value.</summary>
/// <remarks>
/// <para>Purpose: Checks that the default owner is Neutral and that a seat owner keeps its seat.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Neutral has no seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OwnerTests
{
    /// <summary>The default owner is Neutral.</summary>
    /// <remarks>
    /// <para>Purpose: A hex that nobody controls has no entry, and Neutral is an owner of its own.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheDefaultOwnerIsNeutral()
    {
        Assert.Equal(Owner.Neutral, default);
        Assert.Null(Owner.Neutral.Seat);
    }

    /// <summary>A seat owner keeps its seat and differs from Neutral.</summary>
    /// <remarks>
    /// <para>Purpose: The owner of a seat is not Neutral.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatOwnerKeepsItsSeat()
    {
        Assert.Equal(new SeatId(3), Owner.Of(new SeatId(3)).Seat);
        Assert.NotEqual(Owner.Neutral, Owner.Of(new SeatId(1)));
        Assert.Equal(Owner.Of(new SeatId(2)), Owner.Of(new SeatId(2)));
    }
}
