using AgentWars.Core.Seats;
using AgentWars.Presentation.Panels;
using Xunit;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Checks the clock of the planning commanders.</summary>
/// <remarks>
/// <para>Purpose: Ready counts the commanders' own planning time.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The count and the longest time of the planning seats.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlanningClockTests
{
    /// <summary>The time the tests read at.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    /// <summary>With no commander planning the clock is empty.</summary>
    [Fact]
    public void NonePlanningIsNone()
    {
        Assert.Equal(PlanningClock.None, PlanningClock.Of([], Now));
        Assert.Equal(PlanningClock.None, PlanningClock.Of([null, null], Now));
    }

    /// <summary>Two planning commanders give their count and the longer time.</summary>
    [Fact]
    public void TheLongerOfTwoWins() =>
        Assert.Equal(new PlanningClock(2, 40), PlanningClock.Of([Now.AddSeconds(-5), null, Now.AddSeconds(-40)], Now));

    /// <summary>A start in the future reads 0, and whole seconds are cut off.</summary>
    [Fact]
    public void SecondsAreWholeAndNeverNegative()
    {
        Assert.Equal(new PlanningClock(1, 0), PlanningClock.Of([Now.AddSeconds(3)], Now));
        Assert.Equal(new PlanningClock(1, 1), PlanningClock.Of([Now.AddMilliseconds(-1999)], Now));
    }

    /// <summary>Only seats that plan themselves, are not ready and are still in count, stand-ins included.</summary>
    [Fact]
    public void OnlySeatsThatStillPlanCount()
    {
        SeatReadiness[] seats =
        [
            new(new SeatId(1), SeatKind.Human, false, false),
            new(new SeatId(2), SeatKind.Ai, false, false),
            new(new SeatId(3), SeatKind.Ai, true, false),
            new(new SeatId(4), SeatKind.Ai, false, true),
            new(new SeatId(5), SeatKind.Human, false, false) { IsStandIn = true },
        ];
        Assert.Equal(new PlanningClock(2, 10), PlanningClock.ForSeats(seats, _ => Now.AddSeconds(-10), Now));
    }
}
