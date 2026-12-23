using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests how the console follows a replay of the running match.</summary>
/// <remarks>
/// <para>Purpose: Proves that a replay turns the Orders tab off, moves a console that shows Orders to Command, and puts Orders back when it ends.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsoleStateReplayTests
{
    /// <summary>Orders is off during a replay and the other tabs keep their state.</summary>
    [Fact]
    public void OrdersIsOffWhileReplaying()
    {
        Assert.False(ConsoleState.IsEnabled(ConsoleTab.Orders, replaying: true));
        Assert.True(ConsoleState.IsEnabled(ConsoleTab.Orders));
        Assert.True(ConsoleState.IsEnabled(ConsoleTab.Build, replaying: true));
        Assert.False(ConsoleState.Start.Replay(true).Click(ConsoleTab.Orders).Selected == ConsoleTab.Orders);
    }

    /// <summary>A console on Orders moves to Command and goes back, and any other tab stays.</summary>
    [Fact]
    public void OrdersMovesToCommandAndBack()
    {
        ConsoleState onOrders = ConsoleState.Start with { Selected = ConsoleTab.Orders, IsFolded = true };

        ConsoleState replaying = onOrders.Replay(true);
        ConsoleState back = replaying.Replay(false);

        Assert.Equal((ConsoleTab.Command, true, true), (replaying.Selected, replaying.IsFolded, replaying.IsReplaying));
        Assert.Equal((ConsoleTab.Orders, true, false), (back.Selected, back.IsFolded, back.IsReplaying));
        ConsoleState onReports = (ConsoleState.Start with { Selected = ConsoleTab.Reports }).Replay(true).Replay(false);
        Assert.Equal(ConsoleTab.Reports, onReports.Selected);
    }
}
