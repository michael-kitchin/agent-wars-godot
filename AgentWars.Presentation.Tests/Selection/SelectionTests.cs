using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Selection;

namespace AgentWars.Presentation.Tests.Selection;

/// <summary>Tests the selection, the gesture rules and the aim buttons.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's gesture, selection-set and aim-button tests, and checks each rule of the selection model document.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SelectionTests
{
    /// <summary>Makes a unit ID for a test.</summary>
    /// <remarks>
    /// <para>Purpose: Tests need a few distinct units.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A human seat 1 unit of the type and number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type.</param>
    /// <param name="number">The number.</param>
    private static UnitId Unit(UnitType type, int number) => new(new SideCode(SeatKind.Human, 1), type, number);

    /// <summary>Replace, toggle, add, remove and prune keep order and drop repeats.</summary>
    /// <remarks>
    /// <para>Purpose: The selection model's operations.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The documented results.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSelectionKeepsOrderAndDropsRepeats()
    {
        UnitId a = Unit(UnitType.Infantry, 1);
        UnitId b = Unit(UnitType.Armor, 1);
        UnitId c = Unit(UnitType.Naval, 1);
        UnitSelection selection = UnitSelection.Of([a, b, a]);
        Assert.Equal([a, b], selection.Units);
        Assert.Equal([a, b, c], selection.Toggle(c).Units);
        Assert.Equal([b], selection.Toggle(a).Units);
        Assert.Equal([a, b, c], selection.With([c, a]).Units);
        Assert.Equal([a], selection.Without([b]).Units);
        Assert.Equal([b], selection.Keeping(new HashSet<UnitId> { b, c }).Units);
        Assert.True(UnitSelection.Empty.IsEmpty);
        Assert.True(UnitSelection.Empty.Toggle(a).Contains(a));
        Assert.False(UnitSelection.Differ([a, b], [b, a]));
        Assert.True(UnitSelection.Differ([a], [b]));
        Assert.True(UnitSelection.Differ([a], [a, b]));
    }

    /// <summary>A second press close in time and place continues the gesture.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the press cases: 500 ms, 6 pixels, no Shift and a non-empty snapshot.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Keep and restore, or refresh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASecondPressContinuesTheGestureWithinTheLimits()
    {
        var press = new GesturePress { SnapshotAtMs = 1000, SnapshotX = 100, SnapshotY = 100, SnapshotUnitCount = 2, LiveSelectionDiffers = true, Shift = false, X = 103, Y = 106, NowMs = 1500 };
        Assert.Equal(new GestureDecision(false, true, true), MapGesture.Press(press));
        Assert.Equal(new GestureDecision(false, false, true), MapGesture.Press(press with { LiveSelectionDiffers = false }));
        Assert.True(MapGesture.Press(press with { NowMs = 1501 }).RefreshSnapshot);
        Assert.True(MapGesture.Press(press with { Y = 107 }).RefreshSnapshot);
        Assert.True(MapGesture.Press(press with { Shift = true }).RefreshSnapshot);
        Assert.True(MapGesture.Press(press with { SnapshotUnitCount = 0 }).RefreshSnapshot);
        Assert.True(MapGesture.Press(press with { SnapshotAtMs = 0 }).RefreshSnapshot);
    }

    /// <summary>Clicks follow the rules of the selection model.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing during an aim, a hex pick on bare ground, a delayed select for one unit, an immediate toggle for Shift, and the callout otherwise.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The documented actions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ClicksFollowTheSelectionModel()
    {
        var click = new ClickInput(true, false, true, false, 1, 1);
        Assert.Equal(ClickAction.SelectSoleUnit, MapGesture.Click(click));
        Assert.Equal(ClickAction.OpenCallout, MapGesture.Click(click with { SelectableInHex = 2, UnitsInHex = 2 }));
        Assert.Equal(ClickAction.OpenCallout, MapGesture.Click(click with { SelectableInHex = 0, UnitsInHex = 0 }));
        Assert.Equal(ClickAction.ToggleSoleUnit, MapGesture.Click(click with { Shift = true }));
        Assert.Equal(ClickAction.OpenCallout, MapGesture.Click(click with { Shift = true, SelectableInHex = 3, UnitsInHex = 3 }));
        Assert.Equal(ClickAction.PickHex, MapGesture.Click(click with { HitCoin = false }));
        Assert.Equal(ClickAction.Nothing, MapGesture.Click(click with { AimOn = true }));
        Assert.Equal(ClickAction.Nothing, MapGesture.Click(click with { SelectionEnabled = false }));
        Assert.False(MapGesture.PressCancelsScheduledCallout(10, 10, 15, 16));
        Assert.True(MapGesture.PressCancelsScheduledCallout(10, 10, 17, 10));
    }

    /// <summary>A plain click selects only a unit that stands alone.</summary>
    /// <remarks>
    /// <para>Purpose: One selectable unit beside any other unit, whether an enemy, Neutral, another seat's or one aboard it, opens the callout, and Shift still toggles it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Select alone, callout when the hex holds more, toggle with Shift.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlainClickSelectsOnlyAUnitThatStandsAlone()
    {
        var alone = new ClickInput(true, false, true, false, 1, 1);
        Assert.Equal(ClickAction.SelectSoleUnit, MapGesture.Click(alone));
        Assert.Equal(ClickAction.OpenCallout, MapGesture.Click(alone with { UnitsInHex = 2 }));
        Assert.Equal(ClickAction.OpenCallout, MapGesture.Click(alone with { UnitsInHex = 3 }));
        Assert.Equal(ClickAction.ToggleSoleUnit, MapGesture.Click(alone with { Shift = true, UnitsInHex = 2 }));
    }

    /// <summary>The support button follows the selection's types.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases of <c>selectionSupportButtonMode.test.ts</c>.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Hidden, launch, strike and ranged, and each greyed-out reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSupportButtonFollowsTheTypes()
    {
        Assert.False(AimButton.Support([]).IsVisible);
        Assert.Equal(new AimButton(AimMode.Launch, true, true, null), AimButton.Support([UnitType.Missile]));
        Assert.Equal(new AimButton(AimMode.Strike, true, true, null), AimButton.Support([UnitType.Air, UnitType.Air]));
        Assert.Equal(new AimButton(AimMode.Ranged, true, true, null), AimButton.Support([UnitType.Armor, UnitType.Naval]));
        Assert.Equal(AimButton.InfantryCannotFire, AimButton.Support([UnitType.Infantry]).Reason);
        Assert.Equal(AimButton.InfantryCannotFire, AimButton.Support([UnitType.Infantry, UnitType.Armor]).Reason);
        Assert.Equal(AimButton.StrikeNeedsAirOnly, AimButton.Support([UnitType.Air, UnitType.Armor]).Reason);
        Assert.Equal(AimButton.LaunchNeedsMissilesOnly, AimButton.Support([UnitType.Missile, UnitType.Armor]).Reason);
        Assert.All(new[] { UnitType.Air, UnitType.Infantry }.Select(type => AimButton.Support([type, UnitType.Missile])), button => Assert.False(button.IsEnabled));
    }

    /// <summary>The drop button needs air units with infantry aboard.</summary>
    /// <remarks>
    /// <para>Purpose: Shown when every selected unit is air and one carries infantry, on only when all do.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Hidden, off and on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheDropButtonNeedsInfantryAboard()
    {
        Assert.False(AimButton.Drop([]).IsVisible);
        Assert.False(AimButton.Drop([(UnitType.Air, false)]).IsVisible);
        Assert.False(AimButton.Drop([(UnitType.Air, true), (UnitType.Armor, false)]).IsVisible);
        AimButton partial = AimButton.Drop([(UnitType.Air, true), (UnitType.Air, false)]);
        Assert.True(partial.IsVisible);
        Assert.False(partial.IsEnabled);
        Assert.NotNull(partial.Reason);
        Assert.True(AimButton.Drop([(UnitType.Air, true)]).IsEnabled);
    }
}
