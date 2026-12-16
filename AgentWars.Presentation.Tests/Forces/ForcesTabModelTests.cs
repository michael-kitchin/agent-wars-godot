using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Forces;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Forces;

/// <summary>Checks the groups, filters, search and sorts of the Forces tab.</summary>
/// <remarks>
/// <para>Purpose: The order of battle lists every unit, groups by type and counts against the caps without mercenaries.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Groups, counts, filters, search and sorts follow the design.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class ForcesTabModelTests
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
    public ForcesTabModelTests(MapFixture maps) => _maps = maps;

    /// <summary>Starts a match and gives the map and seat 1's view.</summary>
    /// <remarks>
    /// <para>Purpose: Every test starts from a real opening.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The map and the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (GameMap Map, MatchView View) Start()
    {
        GameMap map = _maps.Map("western_europe");
        return (map, OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai), 1));
    }

    /// <summary>Adds a hired infantry unit to a view.</summary>
    /// <remarks>
    /// <para>Purpose: The tests need a mercenary.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The view with one more infantry unit that is hired.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    private static MatchView WithMercenary(MatchView view)
    {
        OwnUnit template = view.Own.Units.First(unit => unit.Id.Type == UnitType.Infantry);
        OwnUnit hired = template with { Id = new UnitId(template.Id.Side, UnitType.Infantry, 900), IsMercenary = true };
        return view with { Own = view.Own with { Units = [.. view.Own.Units, hired] } };
    }

    /// <summary>The groups come in type order, and a mercenary is listed but not counted.</summary>
    /// <remarks>
    /// <para>Purpose: The count matches the top bar's Forces readout.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Titles in order, "{n} of {cap}" without the mercenary, and the mercenary among the rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void GroupsComeInTypeOrderAndAMercenaryIsListedButNotCounted()
    {
        (GameMap map, MatchView view) = Start();
        int infantry = view.Own.Units.Count(unit => unit.Id.Type == UnitType.Infantry);
        int cap = UnitCaps.ForSize(view.Settings.Size).Infantry;
        ForcesTabModel model = ForcesTabModel.Create(map, WithMercenary(view), OrderDrafts.Empty);
        ImmutableArray<ForcesGroup> groups = model.Groups(ForcesTabState.Start);
        string[] order = ["Infantry", "Armor", "Naval", "Air", "Missile"];
        Assert.Equal(order.Where(title => groups.Any(group => group.Title == title)), groups.Select(group => group.Title));
        ForcesGroup first = groups[0];
        Assert.Equal($"{infantry} of {cap}", first.CountText);
        Assert.Equal(infantry + 1, first.Rows.Length);
        Assert.Contains(first.Rows, row => row.IsMercenary);
    }

    /// <summary>The filter counts add up, and the subtitle names mercenaries.</summary>
    /// <remarks>
    /// <para>Purpose: Each filter button shows its count.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: All counts every unit, Mercenary counts one, and the subtitle reads as designed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFilterCountsAndTheSubtitleAreRight()
    {
        (GameMap map, MatchView view) = Start();
        ForcesTabModel plain = ForcesTabModel.Create(map, view, OrderDrafts.Empty);
        int units = view.Own.Units.Count(unit => !unit.IsMercenary);
        Assert.Equal(view.Own.Units.Length, plain.Count(ForcesFilter.All));
        Assert.Equal(0, plain.Count(ForcesFilter.Mercenary));
        Assert.Equal(units == 1 ? "1 unit" : $"{units} units", plain.Subtitle);
        ForcesTabModel hired = ForcesTabModel.Create(map, WithMercenary(view), OrderDrafts.Empty);
        Assert.Equal(1, hired.Count(ForcesFilter.Mercenary));
        Assert.Equal($"{units} + 1 mercenary", hired.Subtitle);
        Assert.Equal(hired.Idle.Length, hired.Count(ForcesFilter.Idle));
        Assert.Equal($"{hired.Idle.Length} idle · key N", hired.IdleNote);
        Assert.Equal(1, hired.Groups(ForcesTabState.Start.Choose(ForcesFilter.Mercenary)).Sum(group => group.Rows.Length));
    }

    /// <summary>A search on a hex code or part of a name ignores case.</summary>
    /// <remarks>
    /// <para>Purpose: The search field finds a unit by name or hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Only matching rows stay, and an empty search keeps all.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SearchMatchesAHexCodeOrANameIgnoringCase()
    {
        (GameMap map, MatchView view) = Start();
        ForcesTabModel model = ForcesTabModel.Create(map, view, OrderDrafts.Empty);
        ForcesTabRow sample = model.Groups(ForcesTabState.Start)[0].Rows[0];
        ImmutableArray<ForcesTabRow> byCode = [.. model.Groups(ForcesTabState.Start.Searching("  " + sample.Code.ToLowerInvariant() + " ")).SelectMany(group => group.Rows)];
        Assert.Contains(byCode, row => row.Unit == sample.Unit);
        Assert.All(byCode, row => Assert.Contains(sample.Code, row.Code + row.Name, StringComparison.OrdinalIgnoreCase));
        ImmutableArray<ForcesTabRow> byName = [.. model.Groups(ForcesTabState.Start.Searching("ARMORED")).SelectMany(group => group.Rows)];
        Assert.All(byName, row => Assert.Equal(UnitType.Armor, row.Unit.Type));
        Assert.Equal(view.Own.Units.Length, model.Groups(ForcesTabState.Start.Searching("  ")).Sum(group => group.Rows.Length));
        Assert.Empty(model.Groups(ForcesTabState.Start.Searching("zzzz")));
        Assert.Equal("No units match.", model.Note(ForcesTabState.Start.Searching("zzzz")));
        Assert.Equal("No units match.", model.Note(ForcesTabState.Start.Choose(ForcesFilter.Mercenary)));
        Assert.Null(model.Note(ForcesTabState.Start));
        Assert.Null(model.Note(ForcesTabState.Start.Toggle(sample.Unit.Type)));
    }

    /// <summary>Sorting by hex orders each group's rows by code.</summary>
    /// <remarks>
    /// <para>Purpose: Groups stay by type and the sort orders what is inside.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Codes in ordinal order inside every group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SortByHexOrdersRowsByCodeAndFoldToggles()
    {
        (GameMap map, MatchView view) = Start();
        ForcesTabModel model = ForcesTabModel.Create(map, view, OrderDrafts.Empty);
        foreach (ForcesGroup group in model.Groups(ForcesTabState.Start.Sorting(ForcesSort.Hex)))
        {
            string[] codes = [.. group.Rows.Select(row => row.Code)];
            Assert.Equal(codes.Order(StringComparer.Ordinal), codes);
        }

        ForcesTabState folded = ForcesTabState.Start.Toggle(UnitType.Armor);
        Assert.Contains(UnitType.Armor, folded.Folded);
        Assert.DoesNotContain(UnitType.Armor, folded.Toggle(UnitType.Armor).Folded);
    }
}
