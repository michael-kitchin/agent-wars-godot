using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Messages;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Tests.Messages;

/// <summary>Tests the lines that a silent commander's tab shows and what closes the message window.</summary>
/// <remarks>
/// <para>Purpose: A seat outside the battle on screen says so, and the window closes on the reference's four planning actions.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AbsenceLinesTests
{
    private static readonly SeatId One = new(1);

    private static readonly SeatId Two = new(2);

    private static readonly SeatId Three = new(3);

    /// <summary>A seat outside the open battle reads the reference's sentence.</summary>
    [Fact]
    public void ASeatOutsideTheBattleSaysSo()
    {
        BattlePlace place = new("tb-1", 1, 3) { Parties = [One, Two] };

        Assert.True(place.Excludes(Three));
        Assert.False(place.Excludes(Two));
        Assert.False(new BattlePlace("tb-1", 1, 3).Excludes(Three));
        Assert.Equal("Not in this battle.", AbsenceText.Line(new SeatStanding(CommanderPhase.StandingOrders, null, null) { NotInBattle = true }, false));
        Assert.Equal("No units left in this battle.", AbsenceText.Line(new SeatStanding(CommanderPhase.StandingOrders, null, null) { NoUnitsInBattle = true }, false));
    }

    /// <summary>A knockout, a time-out and a seat that is planning keep their own lines.</summary>
    [Fact]
    public void KnockoutsAndPlanningWinOverTheBattleLine()
    {
        Assert.Equal("Knocked out on turn 4.", AbsenceText.Line(new SeatStanding(CommanderPhase.Out, 4, null) { NotInBattle = true }, false));
        Assert.Null(AbsenceText.Line(new SeatStanding(CommanderPhase.Planning, null, null) { NotInBattle = true }, false));
        Assert.Null(AbsenceText.Line(new SeatStanding(CommanderPhase.StandingOrders, null, null) { NotInBattle = true }, true));
    }

    /// <summary>The window closes once for a new selection, an aim, a popup and a battle, and not for their ends.</summary>
    [Fact]
    public void TheWindowClosesOnTheFourPlanningActions()
    {
        var triggers = new MessageWindowTriggers();
        ImmutableArray<UnitId> unit = [new UnitId(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 1)];

        Assert.False(triggers.Observe([], AimMode.None, false, false));
        Assert.True(triggers.Observe(unit, AimMode.None, false, false));
        Assert.False(triggers.Observe(unit, AimMode.None, false, false));
        Assert.False(triggers.Observe([], AimMode.None, false, false));
        Assert.True(triggers.Observe([], AimMode.Ranged, false, false));
        Assert.False(triggers.Observe([], AimMode.Ranged, false, false));
        Assert.True(triggers.Observe([], AimMode.None, true, false));
        Assert.False(triggers.Observe([], AimMode.None, false, false));
        Assert.True(triggers.Observe([], AimMode.None, false, true));
        Assert.False(triggers.Observe([], AimMode.None, false, false));
    }
}
