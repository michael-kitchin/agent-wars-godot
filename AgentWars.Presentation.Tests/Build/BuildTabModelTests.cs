using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Support;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;
using System.Collections.Immutable;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Checks what the Build tab lists and how it words each card.</summary>
/// <remarks>
/// <para>Purpose: The tab reads the build popup's own model, so its rows, statuses and filters must agree with the popup.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Rows hold the build hexes, sorted, with the popup's notes and the filters' counts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BuildTabModelTests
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
    public BuildTabModelTests(MapFixture maps) => _maps = maps;

    /// <summary>Starts seat 1's match and gives its map, view and context.</summary>
    /// <remarks>
    /// <para>Purpose: Every test needs a real opening.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The map, the view and a context over the planned state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (GameMap Map, MatchView View, HexTooltipContext Context) Start()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchView view = OpeningMatch.ViewOf(map, state, 1);
        return (map, view, new HexTooltipContext(map, PlanningState.From(map, view), new SeatId(1), HexCodes.For(map)));
    }

    /// <summary>Gives the same context with a changed state.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test set queues or units.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A context over the state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The context.</param>
    /// <param name="state">The new state.</param>
    private static HexTooltipContext Over(HexTooltipContext context, MatchState state) => context with { State = state };

    /// <summary>Makes a queue of one entry for a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Sets production in a state.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The state with the queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="stored">The points stored.</param>
    /// <param name="entries">The queue.</param>
    private static MatchState WithQueue(MatchState state, HexCell cell, int stored, params QueueEntry[] entries) =>
        state with { Production = state.Production.SetItem(cell, new HexProduction([.. entries], stored, null)) };

    /// <summary>The rows are the build hexes, sorted by production and then code.</summary>
    /// <remarks>
    /// <para>Purpose: The same hexes get a marker on the map.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The rows match the build hexes, in the order, and the subtitle counts them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRowsHoldExactlyTheBuildHexesSortedByProductionThenCode()
    {
        (_, MatchView view, HexTooltipContext context) = Start();
        BuildTabModel model = BuildTabModel.Create(context, view, new HashSet<HexCell>());
        HexCell[] expected = [.. context.State.Control.Where(pair => pair.Value == Owner.Of(new SeatId(1))).Select(pair => pair.Key).Where(cell => BuildMarkers.IsBuildHex(context, cell))];
        Assert.NotEmpty(expected);
        Assert.Equal(expected.Order(), model.Rows.Select(row => row.Cell).Order());
        int[] production = [.. model.Rows.Select(row => context.State.Infrastructure.GetValueOrDefault(row.Cell).UrbanCells)];
        Assert.Equal(production.OrderByDescending(value => value), production);
        for (int index = 1; index < model.Rows.Length; index++)
        {
            if (production[index] == production[index - 1])
            {
                Assert.True(string.CompareOrdinal(model.Rows[index - 1].Code, model.Rows[index].Code) <= 0);
            }
        }

        Assert.Equal(expected.Length == 1 ? "1 build hex" : $"{expected.Length} build hexes", model.Subtitle);
        Assert.Equal(expected.Length, model.Count(BuildTabFilter.All));
    }

    /// <summary>A queued hex is Building with chips and a next-in status, and an empty one is Idle.</summary>
    /// <remarks>
    /// <para>Purpose: The statuses and the filters' counts.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One chip for each entry with a count mark, and Nothing queued for an empty hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AQueuedHexIsBuildingAndAnEmptyOneIsIdle()
    {
        (_, MatchView view, HexTooltipContext context) = Start();
        HexCell[] hexes = [.. BuildTabModel.Create(context, view, new HashSet<HexCell>()).Rows.Select(row => row.Cell)];
        Assert.True(hexes.Length >= 2);
        HexCell queued = hexes[0];
        MatchState state = WithQueue(context.State, queued, 0, new QueueEntry(QueueItem.Infantry, 2), new QueueEntry(QueueItem.Fortification, 1));
        BuildTabModel model = BuildTabModel.Create(Over(context, state), view, new HashSet<HexCell>());
        BuildTabRow row = model.Rows.Single(candidate => candidate.Cell == queued);
        Assert.Equal(BuildRowKind.Building, row.Kind);
        Assert.Equal(["Infantry ×2", "Fortification"], row.Chips);
        Assert.StartsWith("next in ", row.StatusText, StringComparison.Ordinal);
        Assert.False(row.IsWarning);
        BuildTabRow idle = model.Rows.First(candidate => candidate.Cell != queued && candidate.Kind == BuildRowKind.Idle);
        Assert.Equal("Nothing queued", idle.StatusText);
        Assert.Empty(idle.Chips);
        Assert.Equal(0, idle.Progress);
        Assert.Equal(1, model.Count(BuildTabFilter.Building));
        Assert.Equal(model.Rows.Length - 1, model.Count(BuildTabFilter.Idle));
        Assert.Null(model.Note(BuildTabFilter.All));
        Assert.Equal(0, model.Count(BuildTabFilter.Paused));
        Assert.Equal("No hexes match.", model.Note(BuildTabFilter.Paused));
    }

    /// <summary>Stored points show as progress against the next item's cost.</summary>
    /// <remarks>
    /// <para>Purpose: The progress bar's number.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Half the cost stored shows 0.5, and more than the cost stops at 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StoredPointsShowAsProgressOfTheNextItem()
    {
        (GameMap map, MatchView view, HexTooltipContext context) = Start();
        HexCell cell = BuildTabModel.Create(context, view, new HashSet<HexCell>()).Rows[0].Cell;
        int cost = BuildRules.ItemCost(map.Profile.Rules, PlainSettings.Off, QueueItem.Infantry);
        BuildTabModel half = BuildTabModel.Create(Over(context, WithQueue(context.State, cell, cost / 2, new QueueEntry(QueueItem.Infantry, 1))), view, new HashSet<HexCell>());
        Assert.Equal((double)(cost / 2) / cost, half.Rows.Single(row => row.Cell == cell).Progress, 6);
        BuildTabModel over = BuildTabModel.Create(Over(context, WithQueue(context.State, cell, cost * 3, new QueueEntry(QueueItem.Infantry, 1))), view, new HashSet<HexCell>());
        Assert.Equal(1.0, over.Rows.Single(row => row.Cell == cell).Progress);
    }

    /// <summary>A queue whose type is at its cap is Paused, with the popup's own note.</summary>
    /// <remarks>
    /// <para>Purpose: One wording for one rule.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The row is Paused, shows the note and is a warning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATypeAtItsCapPausesTheRowWithThePopupsNote()
    {
        (GameMap map, MatchView view, HexTooltipContext context) = Start();
        HexCell cell = BuildTabModel.Create(context, view, new HashSet<HexCell>()).Rows[0].Cell;
        SideCode side = context.State.Units.First(unit => unit.Owner == Owner.Of(new SeatId(1))).Id.Side;
        int cap = UnitCaps.ForSize(context.State.Settings.Size).For(UnitType.Infantry);
        MatchUnit[] extra = [.. Enumerable.Range(0, cap).Select(index => new MatchUnit(new UnitId(side, UnitType.Infantry, 500 + index), Owner.Of(new SeatId(1)), cell, new UnitOrigin(cell, null, Core.Terrain.TerrainKind.Plains, false), 0))];
        MatchState capped = WithQueue(context.State with { Units = [.. context.State.Units, .. extra] }, cell, 0, new QueueEntry(QueueItem.Infantry, 1));
        HexTooltipContext cappedContext = Over(context, capped);
        BuildTabModel model = BuildTabModel.Create(cappedContext, view, new HashSet<HexCell>());
        BuildTabRow row = model.Rows.Single(candidate => candidate.Cell == cell);
        Assert.Equal(BuildRowKind.Paused, row.Kind);
        Assert.True(row.IsWarning);
        Assert.Equal(BuildPopupModel.Create(map, capped, new SeatId(1), cell, null, null)!.PausedNote, row.StatusText);
        Assert.Equal(1, model.Count(BuildTabFilter.Paused));
        Assert.Equal(0, model.Count(BuildTabFilter.Building));
    }

    /// <summary>A hire-only hex shows under Hire and not under All.</summary>
    /// <remarks>
    /// <para>Purpose: It may not be this seat's hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A row with no production text, no chips and "Mercenaries for hire".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHireOnlyHexShowsUnderHireAndNotUnderAll()
    {
        (GameMap map, MatchView view, HexTooltipContext context) = Start();
        HexCell other = map.Hexes.Keys.Order().First(cell => !BuildMarkers.IsBuildHex(context, cell));
        BuildTabModel model = BuildTabModel.Create(context, view, new HashSet<HexCell> { other });
        BuildTabRow row = model.Rows[^1];
        Assert.Equal(other, row.Cell);
        Assert.Equal(BuildRowKind.HireOnly, row.Kind);
        Assert.Equal(string.Empty, row.ProductionText);
        Assert.Equal("Mercenaries for hire", row.StatusText);
        Assert.False(row.IsBuildHex);
        Assert.Equal([other], model.Shown(BuildTabFilter.Hire).Select(shown => shown.Cell));
        Assert.DoesNotContain(model.Shown(BuildTabFilter.All), shown => shown.Cell == other);
    }

    /// <summary>The summary matches the top bar and flags a full cap.</summary>
    /// <remarks>
    /// <para>Purpose: The two places must agree.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The production text holds the shared sum, and the infantry meter is full when the seat is at its cap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSummaryMatchesTheTopBarAndFlagsAFullCap()
    {
        (GameMap map, MatchView view, HexTooltipContext context) = Start();
        BuildTabSummary summary = BuildTabModel.Create(context, view, new HashSet<HexCell>()).Summary;
        int production = SideTotals.Production(map, view, new HashSet<SeatId> { new(1) });
        Assert.Equal($"⚒︎{production:N0} /turn", summary.ProductionText);
        Assert.Equal(["Inf", "Arm", "Nav", "Air", "Msl"], summary.Caps.Select(meter => meter.Label));
        int cap = UnitCaps.ForSize(view.Settings.Size).For(UnitType.Infantry);
        Assert.Equal(cap, summary.Caps[0].Cap);
        OwnUnit template = view.Own.Units.First(unit => unit.Id.Type == UnitType.Infantry);
        OwnUnit[] extra = [.. Enumerable.Range(0, cap).Select(index => template with { Id = new UnitId(template.Id.Side, UnitType.Infantry, 700 + index) })];
        MatchView full = view with { Own = view.Own with { Units = [.. view.Own.Units, .. extra] } };
        Assert.True(BuildTabModel.Create(context, full, new HashSet<HexCell>()).Summary.Caps[0].IsFull);
        Assert.False(summary.Caps[1].IsFull);
    }

    /// <summary>A knocked-out viewer gets an empty model.</summary>
    /// <remarks>
    /// <para>Purpose: The tab shows its empty text for a seat with no hexes.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No rows, and the empty text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockedOutViewerGetsAnEmptyModel()
    {
        (_, MatchView view, HexTooltipContext context) = Start();
        MatchState gone = context.State with { Seats = [.. context.State.Seats.Select(seat => seat.Id == new SeatId(1) ? seat with { Knockout = new AgentWars.Core.Outcomes.SeatKnockout(1, null, []) } : seat)] };
        BuildTabModel model = BuildTabModel.Create(Over(context, gone), view, new HashSet<HexCell>());
        Assert.True(model.IsEmpty);
        Assert.Equal("You hold no build hexes.", BuildTabModel.EmptyText);
        Assert.Equal("You hold no build hexes.", model.Note(BuildTabFilter.Hire));
        Assert.Equal("0 build hexes", model.Subtitle);
    }
}
