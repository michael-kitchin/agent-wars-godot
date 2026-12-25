using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Checks what a press on a Build tab card does.</summary>
/// <remarks>
/// <para>Purpose: The Keep building pill must never open a popup or change the selection, and row presses follow the selection rules.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each press gives the state, hex to open and edit that the plan sets out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BuildTabStateTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public BuildTabStateTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes a model of seat 1's opening with one hire-only hex.</summary>
    /// <remarks>
    /// <para>Purpose: The presses need a model.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The model and the hire-only hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (BuildTabModel Model, HexCell HireOnly) Start()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchView view = OpeningMatch.ViewOf(map, state, 1);
        var context = new HexTooltipContext(map, PlanningState.From(map, view), new SeatId(1), HexCodes.For(map));
        HexCell other = map.Hexes.Keys.Order().First(cell => !BuildMarkers.IsBuildHex(context, cell));
        return (BuildTabModel.Create(context, view, new HashSet<HexCell> { other }), other);
    }

    /// <summary>A Keep press sends the toggled edit and nothing else.</summary>
    /// <remarks>
    /// <para>Purpose: The pill is a toggle that acts at once.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The edit turns Keep building on or off, never opens a popup and never changes the selection, even for a selected row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKeepPressTogglesTheEditAndNeverOpensOrSelects()
    {
        (BuildTabModel model, _) = Start();
        BuildTabRow on = model.Rows.First(row => row.IsBuildHex) with { KeepEnabled = true, KeepBuilding = true };
        BuildTabRow off = on with { Cell = model.Rows[1].Cell, KeepBuilding = false };
        BuildTabModel changed = ModelWith(model, on, off);
        BuildTabState selected = BuildTabState.Start with { Selected = [on.Cell] };
        BuildTabStep turnOff = selected.Press(new BuildTabPress(BuildTabPressKind.Keep, on.Cell, false), changed, false);
        Assert.Equal(new KeepBuildingEdit(on.Cell, false), turnOff.Edit);
        Assert.Null(turnOff.Open);
        Assert.Equal(selected, turnOff.State);
        BuildTabStep turnOn = selected.Press(new BuildTabPress(BuildTabPressKind.Keep, off.Cell, true), changed, false);
        Assert.Equal(new KeepBuildingEdit(off.Cell, true), turnOn.Edit);
        Assert.Null(turnOn.Open);
        Assert.Equal(selected, turnOn.State);
    }

    /// <summary>A Keep press makes no edit when it cannot change or a turn plays back.</summary>
    /// <remarks>
    /// <para>Purpose: A disabled pill and playback do nothing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No edit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKeepPressMakesNoEditWhenDisabledOrPlaying()
    {
        (BuildTabModel model, _) = Start();
        BuildTabRow disabled = model.Rows[0] with { KeepEnabled = false };
        BuildTabRow enabled = model.Rows[1] with { KeepEnabled = true };
        BuildTabModel changed = ModelWith(model, disabled, enabled);
        Assert.Null(BuildTabState.Start.Press(new BuildTabPress(BuildTabPressKind.Keep, disabled.Cell, false), changed, false).Edit);
        Assert.Null(BuildTabState.Start.Press(new BuildTabPress(BuildTabPressKind.Keep, enabled.Cell, false), changed, true).Edit);
    }

    /// <summary>A plain row press opens the hex and selects it alone.</summary>
    /// <remarks>
    /// <para>Purpose: The camera glides there and its popup opens, and the card is outlined as a shift-click outlines it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Open names the hex, the selection holds only that build hex, and a hire-only hex clears it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARowPressWithoutShiftOpensTheHexAndSelectsItAlone()
    {
        (BuildTabModel model, HexCell hireOnly) = Start();
        HexCell first = model.Rows[0].Cell;
        BuildTabState selected = BuildTabState.Start with { Selected = [model.Rows[1].Cell, first] };
        BuildTabStep step = selected.Press(new BuildTabPress(BuildTabPressKind.Row, first, false), model, false);
        Assert.Equal(first, step.Open);
        Assert.Equal([first], step.State.Selected);
        BuildTabStep hire = selected.Press(new BuildTabPress(BuildTabPressKind.Row, hireOnly, false), model, false);
        Assert.Equal(hireOnly, hire.Open);
        Assert.Empty(hire.State.Selected);
    }

    /// <summary>Shift toggles a build hex and ignores a hire-only hex.</summary>
    /// <remarks>
    /// <para>Purpose: The selection keeps click order, and a hire-only hex cannot join it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Hexes join in click order and leave on a second press, and together returns them and clears the selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShiftTogglesBuildHexesAndIgnoresAHireOnlyHex()
    {
        (BuildTabModel model, HexCell hireOnly) = Start();
        HexCell a = model.Rows[0].Cell;
        HexCell b = model.Rows[1].Cell;
        BuildTabState state = BuildTabState.Start;
        state = state.Press(new BuildTabPress(BuildTabPressKind.Row, b, true), model, false).State;
        state = state.Press(new BuildTabPress(BuildTabPressKind.Row, a, true), model, false).State;
        Assert.Equal([b, a], state.Selected);
        Assert.True(state.CanEditSelected(model));
        BuildTabStep ignored = state.Press(new BuildTabPress(BuildTabPressKind.Row, hireOnly, true), model, false);
        Assert.Equal(state, ignored.State);
        Assert.Null(ignored.Open);
        (ImmutableArray<HexCell> hexes, BuildTabState after) = state.TakeSelected();
        Assert.Equal([b, a], hexes);
        Assert.Empty(after.Selected);
        Assert.False(after.CanEditSelected(model));
        BuildTabState one = state.Press(new BuildTabPress(BuildTabPressKind.Row, b, true), model, false).State;
        Assert.Equal([a], one.Selected);
        Assert.True(one.CanEditSelected(model));
    }

    /// <summary>Select All takes every build hex that the filter lists, and both footer buttons are off when the filter lists none.</summary>
    /// <remarks>
    /// <para>Purpose: The owner asked for Select All to select the listed hexes, and for it and Edit Selected to be off when nothing is listed.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The listed build hexes in list order replace the selection, a hire-only hex is never selected, a Hire filter that lists only hire-only hexes has nothing to select, and a filter that lists nothing turns both buttons off even with hexes selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SelectAllTakesTheListedBuildHexes()
    {
        (BuildTabModel model, HexCell hireOnly) = Start();
        ImmutableArray<HexCell> builds = [.. model.Shown(BuildTabFilter.All).Select(row => row.Cell)];
        BuildTabState state = BuildTabState.Start with { Selected = [hireOnly] };

        Assert.True(state.CanSelectAll(model));
        BuildTabState all = state.SelectAll(model);
        Assert.Equal(builds, all.Selected);
        Assert.DoesNotContain(hireOnly, all.Selected);

        BuildTabRow idle = model.Rows.First(row => row.IsBuildHex) with { Kind = BuildRowKind.Idle };
        BuildTabModel noPaused = BuildTabModel.FromRows(model.Summary, [.. model.Rows.Where(row => row.Kind != BuildRowKind.Paused && row.Cell != idle.Cell), idle]);
        BuildTabState paused = all.Choose(BuildTabFilter.Paused);
        Assert.Empty(noPaused.Shown(BuildTabFilter.Paused));
        Assert.False(paused.CanSelectAll(noPaused));
        Assert.False(paused.CanEditSelected(noPaused));
        Assert.True(all.CanEditSelected(noPaused));

        BuildTabModel hireOnlyListed = BuildTabModel.FromRows(model.Summary, [.. model.Rows.Where(row => !row.IsBuildHex || !row.CanHire)]);
        BuildTabState hire = BuildTabState.Start.Choose(BuildTabFilter.Hire);
        Assert.NotEmpty(hireOnlyListed.Shown(BuildTabFilter.Hire));
        Assert.False(hire.CanSelectAll(hireOnlyListed));
        Assert.Empty(hire.SelectAll(hireOnlyListed).Selected);
    }

    /// <summary>A new model drops selected hexes that are no longer build hexes.</summary>
    /// <remarks>
    /// <para>Purpose: A lost hex leaves the selection.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only hexes that are still rows remain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KeepingDropsHexesThatAreNoLongerBuildHexes()
    {
        (BuildTabModel model, HexCell hireOnly) = Start();
        HexCell a = model.Rows[0].Cell;
        BuildTabState state = BuildTabState.Start with { Selected = [a, hireOnly] };
        Assert.Equal([a], state.Keeping(model).Selected);
        Assert.Equal(BuildTabFilter.Idle, state.Choose(BuildTabFilter.Idle).Filter);
    }

    /// <summary>Replaces two rows of a model for a test.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test set the Keep building flags.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A model whose first rows are the two given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="first">The new first row.</param>
    /// <param name="second">The new second row.</param>
    private static BuildTabModel ModelWith(BuildTabModel model, BuildTabRow first, BuildTabRow second) =>
        BuildTabModel.FromRows(model.Summary, [first, second, .. model.Rows.Skip(2)]);
}
