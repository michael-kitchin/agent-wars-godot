using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Commanders;

/// <summary>Checks that a change of tool groups reaches the next consultation of every model-led seat.</summary>
/// <remarks>
/// <para>Purpose: The cells of the Commanders tab apply to all commanders and must not cancel a consultation that is running.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Seats led now and seats led later use the groups, and the mode follows the Events cell.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ToolGroupChangeTests
{
    /// <summary>A setup that can plan.</summary>
    private static CommanderSetup Setup() => new(new ApiKey("test-key-one"), "test/alpha", null, ProviderSort.Throughput);

    /// <summary>A roster with one seat led by a model.</summary>
    private static CommanderRoster Led(SeatId seat)
    {
        var roster = new CommanderRoster(null, null, new FakeModelCalls((_, _, _) => Task.FromException<ChatResult>(new InvalidOperationException("No call is expected."))), ConsultMode.Events, true);
        roster.Want(seat, Setup());
        roster.Apply(seat);
        return roster;
    }

    /// <summary>A led seat uses the groups from its next consultation.</summary>
    /// <remarks>
    /// <para>Purpose: The Commanders tab sets the groups of every commander.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The settings hold the chosen groups, and Precomputation follows its own cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChangedGroupsReachALedSeat()
    {
        var seat = new SeatId(2);
        CommanderRoster roster = Led(seat);
        Assert.Null(roster.SeatOf(seat)!.Commander.Settings.EnabledGroups);

        roster.ChangeTools(["planning", "orders"], true);

        ConsultSettings settings = roster.SeatOf(seat)!.Commander.Settings;
        Assert.Equal(["planning", "orders"], settings.EnabledGroups!.Value);
        Assert.False(settings.UsePrecomputation);
        roster.ChangeTools(["precomputation"], true);
        Assert.True(roster.SeatOf(seat)!.Commander.Settings.UsePrecomputation);
    }

    /// <summary>The Events cell is the consultation mode.</summary>
    /// <remarks>
    /// <para>Purpose: Events decides when a seat is consulted.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The mode is every turn while Events is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EventsOffConsultsEveryTurn()
    {
        var seat = new SeatId(3);
        CommanderRoster roster = Led(seat);
        Assert.Equal(ConsultMode.Events, roster.SeatOf(seat)!.Mode);

        roster.ChangeTools([], false);
        Assert.Equal(ConsultMode.EveryTurn, roster.SeatOf(seat)!.Mode);
        roster.ChangeTools([], true);
        Assert.Equal(ConsultMode.Events, roster.SeatOf(seat)!.Mode);
    }

    /// <summary>A seat that gets its model after the change uses the groups too.</summary>
    /// <remarks>
    /// <para>Purpose: The player can pick a model after the cells.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The new seat has the groups and the mode.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatLedLaterUsesTheChosenGroups()
    {
        var roster = new CommanderRoster(null, null, new FakeModelCalls((_, _, _) => Task.FromException<ChatResult>(new InvalidOperationException("No call is expected."))), ConsultMode.Events, true);
        roster.ChangeTools(["memory"], false);
        var seat = new SeatId(4);

        roster.Want(seat, Setup());
        roster.Apply(seat);

        ModelSeat led = roster.SeatOf(seat)!;
        Assert.Equal(["memory"], led.Commander.Settings.EnabledGroups!.Value);
        Assert.Equal(ConsultMode.EveryTurn, led.Mode);
    }
}
