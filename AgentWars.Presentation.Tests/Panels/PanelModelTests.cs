using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests the top bar, the stack callout and the selection panel on a real opening.</summary>
/// <remarks>
/// <para>Purpose: These models read a view and a board, so the tests use the western Europe opening for two seats and for three.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class PanelModelTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Maps load once.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test class.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The fixture.</param>
    public PanelModelTests(MapFixture maps) => _maps = maps;

    /// <summary>The top bar lists this seat first, marks it, and shows status words.</summary>
    /// <remarks>
    /// <para>Purpose: Chips, the date block and View as.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Seat 2 first and marked, an AI that is not ready thinking, a ready seat ready, no View as, and a date with a turn line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTopBarListsChipsAndTheDate()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Ai, SeatKind.Human, SeatKind.Ai), 2);
        TopBarModel bar = TopBarModel.Create(map, view, [new(new SeatId(1), SeatKind.Ai, false, false), new(new SeatId(2), SeatKind.Human, false, false), new(new SeatId(3), SeatKind.Ai, true, false)], new SeatId(2), _ => 65);
        Assert.Equal([2, 1, 3], bar.Chips.Select(chip => chip.Seat.Number));
        Assert.True(bar.Chips[0].IsYou);
        Assert.Equal(["Planning", "Thinking 1:05", "Ready"], bar.Chips.Select(chip => chip.StatusText));
        Assert.Empty(bar.ViewAs);
        Assert.Equal("Turn 1 · Planning", bar.Turn);
        Assert.Contains("Year 1", bar.Date, StringComparison.Ordinal);
        Assert.Equal(["Production", "Credits", "Forces", "Your home", "Enemy homes"], bar.Readouts.Select(readout => readout.Caption));
        Assert.StartsWith("\u2692", bar.Readouts[0].Value, StringComparison.Ordinal);
        Assert.Equal("/turn", bar.Readouts[0].Suffix);
        MatchView finished = view with { CityCounts = [new(new SeatId(1), 2), new(new SeatId(2), 3), new(new SeatId(3), 0)] };
        Assert.Equal("Enemy homes", TopBarModel.Create(map, finished, [new(new SeatId(1), SeatKind.Ai, false, false), new(new SeatId(2), SeatKind.Human, false, false), new(new SeatId(3), SeatKind.Ai, true, false)], new SeatId(2), _ => 65).Readouts[^1].Caption);
    }

    /// <summary>A waiting time does not change the look of the bar, but a status does.</summary>
    /// <remarks>
    /// <para>Purpose: The client redraws every second and skips the rebuild when the look is equal.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Models that differ only in the seconds are alike, and one with another ready seat is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBarLooksTheSameWhileOnlyTheSecondsRun()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Ai, SeatKind.Human, SeatKind.Ai), 2);
        SeatReadiness[] waiting = [new(new SeatId(1), SeatKind.Ai, false, false), new(new SeatId(2), SeatKind.Human, false, false), new(new SeatId(3), SeatKind.Ai, false, false)];
        SeatReadiness[] oneReady = [new(new SeatId(1), SeatKind.Ai, true, false), new(new SeatId(2), SeatKind.Human, false, false), new(new SeatId(3), SeatKind.Ai, false, false)];
        TopBarModel first = TopBarModel.Create(map, view, waiting, new SeatId(2), _ => 5);
        Assert.True(first.HasSameLook(TopBarModel.Create(map, view, waiting, new SeatId(2), _ => 6)));
        Assert.False(first.HasSameLook(TopBarModel.Create(map, view, oneReady, new SeatId(2), _ => 5)));
        Assert.False(first.HasSameLook(null));
    }

    /// <summary>An observer's bar has the production and forces of every side and no home readouts.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's null viewer.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only Production and Forces, with the cap scaled by the sides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnObserversReadoutsCoverEverySide()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = AllSidesView.For(map, OpeningMatch.Start(map, false, SeatKind.Ai, SeatKind.Ai));
        TopBarModel bar = TopBarModel.Create(map, view, [], null, null);
        Assert.Equal(["Production", "Forces"], bar.Readouts.Select(readout => readout.Caption));
        Assert.Equal("/72", bar.Readouts[1].Suffix);
    }

    /// <summary>An observer gets View as with every side and no "You".</summary>
    /// <remarks>
    /// <para>Purpose: While observing, the bar says Observing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: All sides first, one choice per seat, and no chip is "You".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnObserverGetsViewAs()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = AllSidesView.For(map, OpeningMatch.Start(map, false, SeatKind.Ai, SeatKind.Ai));
        TopBarModel bar = TopBarModel.Create(map, view, [], null, null);
        Assert.Equal(3, bar.ViewAs.Length);
        Assert.Null(bar.ViewAs[0].Seat);
        Assert.DoesNotContain(bar.Chips, chip => chip.IsYou);
        Assert.Equal("Turn 1 · Observing", bar.Turn);
    }

    /// <summary>The callout names other seats' units only in matches of three or more seats.</summary>
    /// <remarks>
    /// <para>Purpose: Rows, toggles and the All control.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Own rows have toggles. The All control selects them, with and without Shift, and a plain toggle replaces the selection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCalloutRowsAndAllControl()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        MapBoard board = MapBoard.Create(map, view, new SeatId(1));
        UnitPile pile = board.Piles.First(candidate => candidate.Units.Any(unit => unit.Owner.Seat == new SeatId(1)));
        StackCalloutModel model = StackCalloutModel.Create(map, view, pile, UnitSelection.Empty, new SeatId(1));
        Assert.Equal(pile.Units.Length, model.Rows.Length);
        Assert.All(model.Rows.Where(row => row.Unit.Owner.Seat == new SeatId(1) && row.Unit.Carrier is null), row => Assert.True(row.HasToggle));
        Assert.True(model.HasAll);
        (UnitSelection all, bool closes) = model.PressAll(false);
        Assert.True(closes);
        Assert.Equal(model.Selectable.Length, all.Units.Length);
        StackCalloutModel selected = StackCalloutModel.Create(map, view, pile, all, new SeatId(1));
        (UnitSelection none, bool stays) = selected.PressRemoveAll();
        Assert.False(stays);
        Assert.Empty(none.Units);
        Assert.Equal(all.Units.Length, model.PressAll(true).Selection.Units.Length);
        CalloutRow first = model.Rows.First(row => row.HasToggle);
        Assert.Equal([first.Unit.Id], model.PressToggle(first, false).Selection.Units);
    }

    /// <summary>The selection panel counts, hints and lists rows.</summary>
    /// <remarks>
    /// <para>Purpose: The first line, hint, chips, rows and aim buttons of one selected unit and of a group.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A single unit has no count text. A group counts. Nothing selected gives null. Playback and aim change the hint.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSelectionPanelDescribesTheSelection()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        MapBoard board = MapBoard.Create(map, view, new SeatId(1));
        BoardUnit[] own = [.. board.Piles.SelectMany(pile => pile.Units).Where(unit => unit.Owner.Seat == new SeatId(1) && unit.Carrier is null)];
        SelectionPanelInput input = new() { Map = map, View = view, Board = board, Selection = UnitSelection.Empty, Drafts = OrderDrafts.Empty };
        Assert.Null(SelectionPanelModel.Create(input));
        SelectionPanelModel one = SelectionPanelModel.Create(input with { Selection = UnitSelection.Of([own[0].Id]) })!;
        Assert.Null(one.CountText);
        Assert.Equal(own[0], one.OnlyUnit);
        Assert.Single(one.Rows);
        Assert.Equal("No orders", one.Rows[0].OrderText);
        Assert.NotEmpty(one.Chips);
        Assert.Equal(SelectionPanelModel.HintPlayback, SelectionPanelModel.Create(input with { Selection = UnitSelection.Of([own[0].Id]), PlaybackRunning = true })!.Hint);
        Assert.Equal(SelectionPanelModel.HintTargeting, SelectionPanelModel.Create(input with { Selection = UnitSelection.Of([own[0].Id]), Aim = AimMode.Ranged })!.Hint);
        SelectionPanelModel group = SelectionPanelModel.Create(input with { Selection = UnitSelection.Of(own.Take(3).Select(unit => unit.Id)) })!;
        Assert.Equal(own.Take(3).Count(unit => unit.Cell == own[0].Cell), int.Parse(group.CountText!.Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(4, SelectionPanelModel.StrikeTargets.Length);
    }

    /// <summary>The hint follows the selected types.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the hint table: missiles, air and the rest.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One sentence for each case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HintsFollowTheTypes()
    {
        Assert.Equal("Missiles can't move · right-click to deselect", SelectionPanelModel.HintFor(false, false, [UnitType.Missile]));
        Assert.Equal("Missiles can't move with other units", SelectionPanelModel.HintFor(false, false, [UnitType.Missile, UnitType.Infantry]));
        Assert.Equal("Double-click a hex to ferry · right-click to deselect", SelectionPanelModel.HintFor(false, false, [UnitType.Air]));
        Assert.Equal("Air units can't move with other units", SelectionPanelModel.HintFor(false, false, [UnitType.Air, UnitType.Armor]));
        Assert.Equal("Double-click a hex to move · right-click to deselect", SelectionPanelModel.HintFor(false, false, [UnitType.Armor]));
    }
}
