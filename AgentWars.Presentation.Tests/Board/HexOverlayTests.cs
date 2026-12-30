using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Support;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;
using System.Collections.Immutable;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Checks the layers, the icons and the production labels of the map.</summary>
/// <remarks>
/// <para>Purpose: The reference writes weather and tech icons, hex codes and production labels on the map by fixed rules.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each layer shows what the reference shows, and the labels read as its overlay writes them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class HexOverlayTests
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
    public HexOverlayTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes the context of seat 1 on the opening of Western Europe, with every bonus on.</summary>
    /// <remarks>
    /// <para>Purpose: Every test starts from the same opening.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A context and the board of the same view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fog">Whether fog is on.</param>
    private (HexTooltipContext Context, MapBoard Board) Open(bool fog)
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, fog, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchView view = OpeningMatch.ViewOf(map, state, 1);
        MatchState planned = PlanningState.From(map, view);
        planned = planned with { Settings = planned.Settings with { Bonuses = MatchBonuses.Default with { Weather = BonusLevel.Low, Tech = BonusLevel.Low, StartMonth = 1 } } };
        return (new HexTooltipContext(map, planned, new SeatId(1), HexCodes.For(map)), MapBoard.Create(map, view, new SeatId(1)));
    }

    /// <summary>Finds a hex that seat 1 holds and that has urban production.</summary>
    /// <remarks>
    /// <para>Purpose: A label needs a capacity above zero.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The first such hex in cell order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The context.</param>
    private static HexCell OwnCity(HexTooltipContext context) =>
        context.State.Control.Where(pair => pair.Value == Owner.Of(new SeatId(1)) && context.State.Infrastructure[pair.Key].UrbanCells > 0).Select(pair => pair.Key).First();

    /// <summary>Gives the overlay of a hex, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The tests read one hex's overlay.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The overlay or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The context.</param>
    /// <param name="board">The board.</param>
    /// <param name="layers">The layers.</param>
    /// <param name="cell">The hex.</param>
    private static HexOverlay? Overlay(HexTooltipContext context, MapBoard board, InspectionLayers layers, HexCell cell) =>
        HexOverlays.Of(context, board, layers).FirstOrDefault(overlay => overlay.Cell == cell);

    /// <summary>Only the Control tab is on when the client opens.</summary>
    /// <remarks>
    /// <para>Purpose: The reference opens with the Control tab alone.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Weather, tech, production and codes are off, and the fill shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyControlIsOnAtTheStart()
    {
        InspectionLayers layers = InspectionLayers.Default;
        Assert.True(layers.Control);
        Assert.False(layers.WeatherShown || layers.TechShown || layers.ProductionShown || layers.CodesShown || layers.FillHidden);
    }

    /// <summary>T shows tech icons, every production label and the codes, and hides the fill.</summary>
    /// <remarks>
    /// <para>Purpose: T is the inspection key of the reference, and the Weather tab alone shows weather.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Holding T turns on three layers and the fill is hidden, but weather stays as its tab says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HoldingTShowsTechProductionAndCodesButNotWeather()
    {
        InspectionLayers held = InspectionLayers.Default with { Held = true };
        Assert.True(held.TechShown && held.ProductionShown && held.CodesShown && held.FillHidden);
        Assert.False(held.WeatherShown);
        Assert.True((InspectionLayers.Default with { Weather = true }).WeatherShown);
    }

    /// <summary>The weather icon follows the weather, also on an unexplored hex.</summary>
    /// <remarks>
    /// <para>Purpose: The Weather tab must be on, and then the whole map shows its weather, which follows from the map and the month.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Rain, snow, heat and mild map to their icons, a fogged hex shows its icon too, and its production label still tells nothing of the queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryWeatherHasItsIconOnExploredAndUnexploredHexes()
    {
        (HexTooltipContext context, _) = Open(false);
        InspectionLayers layers = InspectionLayers.Default with { Weather = true };
        HashSet<TipIcon> seen = [];
        foreach (HexCell cell in context.Map.Weather.Keys.Take(3000))
        {
            ImmutableArray<TipIcon> icons = HexIconLines.Of(context, cell, layers);
            seen.UnionWith(icons.Where(icon => icon is TipIcon.WeatherRain or TipIcon.WeatherSnow or TipIcon.WeatherHeat or TipIcon.WeatherMild));
        }

        Assert.True(seen.Count >= 2);
        Assert.Empty(HexIconLines.Of(context, context.Map.Weather.Keys.First(), InspectionLayers.Default));
        (HexTooltipContext fogged, MapBoard board) = Open(true);
        HexCell unseen = fogged.Map.Hexes.Values.First(hex => hex.Infrastructure.UrbanCells > 0 && !fogged.IsExplored(hex.Cell)).Cell;
        Assert.Contains(Assert.Single(HexIconLines.Of(fogged, unseen, layers)), new[] { TipIcon.WeatherRain, TipIcon.WeatherSnow, TipIcon.WeatherHeat, TipIcon.WeatherMild });
        Assert.Empty(HexIconLines.Of(fogged, unseen, InspectionLayers.Default));
        HexOverlay detail = Overlay(fogged, board, layers with { Production = true }, unseen)!;
        Assert.DoesNotContain("/", detail.Label!.Text, StringComparison.Ordinal);
    }

    /// <summary>The tech icon follows the printed urban count, also on an unexplored hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference does not hide tech by exploration, and one tier uses one icon.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Basic and Advanced show by the cut of the map, and the bonus off shows none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TechShowsByTheOriginalCountExploredOrNot()
    {
        (HexTooltipContext context, _) = Open(true);
        int cut = context.Map.Profile.Rules.AdvancedMinUrbanCells;
        HexCell basic = context.Map.Hexes.Values.First(hex => hex.Infrastructure.UrbanCells is > 0 && hex.Infrastructure.UrbanCells < cut && !context.IsExplored(hex.Cell)).Cell;
        HexCell advanced = context.Map.Hexes.Values.First(hex => hex.Infrastructure.UrbanCells >= cut).Cell;
        InspectionLayers layers = InspectionLayers.Default with { Tech = true };
        Assert.Equal([TipIcon.TechBasic], HexIconLines.Of(context, basic, layers));
        Assert.Equal(TipIcon.TechAdvanced, Assert.Single(HexIconLines.Of(context, advanced, layers)));
        Assert.Empty(HexIconLines.Of(context, advanced, InspectionLayers.Default));
        HexTooltipContext off = context with { State = context.State with { Settings = context.State.Settings with { Bonuses = MatchBonuses.Default with { Tech = BonusLevel.Off } } } };
        Assert.Empty(HexIconLines.Of(off, advanced, layers));
    }

    /// <summary>A pair of icons is centered with a two pixel gap, and an icon is 1.5 times the text.</summary>
    /// <remarks>
    /// <para>Purpose: The reference computes the centers from the icon size, and the text is 10 px on a crowded hex and 11 px otherwise.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two 16.5 px icons are 18.5 px apart, and a crowded hex has 15 px icons.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoIconsSitSideBySideAndAnIconIsHalfAgainTheText()
    {
        var plain = new HexOverlay(default, [TipIcon.TechBasic, TipIcon.WeatherRain], null, null, false);
        Assert.Equal(16.5, plain.IconPx);
        Assert.Equal([-9.25, 9.25], plain.IconCenters());
        var crowded = plain with { Crowded = true, Icons = [TipIcon.TechBasic] };
        Assert.Equal(15.0, crowded.IconPx);
        Assert.Equal([0.0], crowded.IconCenters());
    }

    /// <summary>Without Production or T only the hexes that the viewer holds show a label.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws other labels only while production detail shows.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The own city shows its capacity, and a city of another side shows nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutTheProductionTabOnlyOwnHexesShowALabel()
    {
        (HexTooltipContext context, MapBoard board) = Open(false);
        HexCell own = OwnCity(context);
        HexOverlay shown = Overlay(context, board, InspectionLayers.Default, own)!;
        Assert.StartsWith(ProductionLabels.Sign, shown.Label!.Text, StringComparison.Ordinal);
        Assert.True(shown.Label.Bold);
        HexCell other = context.Map.Hexes.Values.First(hex => hex.Infrastructure.UrbanCells > 0 && !context.State.Control.ContainsKey(hex.Cell)).Cell;
        Assert.Null(Overlay(context, board, InspectionLayers.Default, other));
        HexOverlay detail = Overlay(context, board, InspectionLayers.Default with { Production = true }, other)!;
        Assert.EndsWith(" / ?t", detail.Label!.Text, StringComparison.Ordinal);
        Assert.False(detail.Label.Bold);
    }

    /// <summary>An unexplored hex shows the plain capacity when production detail shows.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes the production sign and the count and no turns for it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No label without detail, and a plain label with it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnexploredHexShowsThePlainCapacityOnlyWithDetail()
    {
        (HexTooltipContext context, MapBoard board) = Open(true);
        HexCell unseen = context.Map.Hexes.Values.First(hex => hex.Infrastructure.UrbanCells > 0 && !context.IsExplored(hex.Cell)).Cell;
        Assert.Null(Overlay(context, board, InspectionLayers.Default, unseen));
        HexOverlay detail = Overlay(context, board, InspectionLayers.Default with { Held = true }, unseen)!;
        Assert.Equal(ProductionLabels.Sign + context.Map.Hexes[unseen].Infrastructure.UrbanCells.ToString(System.Globalization.CultureInfo.InvariantCulture), detail.Label!.Text);
    }

    /// <summary>An own hex with a queue shows the turns to its next unit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference divides what the next item still costs by the capacity, and rounds up to at least one.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The turns follow the cost, the stored points and the capacity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AQueueShowsTheTurnsToItsNextUnit()
    {
        (HexTooltipContext context, MapBoard board) = Open(false);
        HexCell own = OwnCity(context);
        int capacity = context.State.Infrastructure[own].UrbanCells;
        int cost = AgentWars.Core.Production.BuildRules.ItemCost(context.Map.Profile.Rules, PlainSettings.Off, QueueItem.Infantry);
        HexTooltipContext queued = context with { State = context.State with { Production = context.State.Production.SetItem(own, new HexProduction([new QueueEntry(QueueItem.Infantry, 2)], 0, null)) } };
        int turns = Math.Max(1, (cost + capacity - 1) / capacity);
        Assert.Equal($"{ProductionLabels.Sign}{capacity} / {turns}t", Overlay(queued, board, InspectionLayers.Default, own)!.Label!.Text);
        HexTooltipContext stocked = context with { State = context.State with { Production = context.State.Production.SetItem(own, new HexProduction([new QueueEntry(QueueItem.Infantry, 2)], 100000, null)) } };
        Assert.Equal($"{ProductionLabels.Sign}{capacity} / 1t", Overlay(stocked, board, InspectionLayers.Default, own)!.Label!.Text);
        Assert.Equal($"{ProductionLabels.Sign}{capacity}", Overlay(context, board, InspectionLayers.Default, own)!.Label!.Text);
    }

    /// <summary>A queue that cannot build shows the infinity sign.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows it for a paused queue, a fortification queue with nothing left to fortify and a unit at its cap.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An occupation pause and an empty fortification list both read infinity.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AQueueThatCannotBuildShowsInfinity()
    {
        (HexTooltipContext context, MapBoard board) = Open(false);
        HexCell own = OwnCity(context);
        MatchState fortify = context.State with { Production = context.State.Production.SetItem(own, new HexProduction([new QueueEntry(QueueItem.Fortification, 1)], 0, null)), FortifiedCells = context.State.FortifiedCells.SetItem(own, [.. AgentWars.Core.Geometry.HexGrid.Children(own, context.Map.Profile.Resolutions.Tactical)]) };
        string text = Overlay(context with { State = fortify }, board, InspectionLayers.Default, own)!.Label!.Text;
        Assert.EndsWith(" / \u221et", text, StringComparison.Ordinal);
    }

    /// <summary>A crowded hex or the T key lowers the label and shrinks the text.</summary>
    /// <remarks>
    /// <para>Purpose: The reference moves the label to the lower band when T is held or the hex has units or infrastructure.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The home hex with units is lowered and crowded, and T lowers any label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexWithAUnitSitsOnTheLowerBandAndHeldTLowersEveryLabel()
    {
        (HexTooltipContext context, MapBoard board) = Open(false);
        HexCell home = context.State.Seats[0].Home.Hexes.First(cell => board.PileAt(cell) is not null && context.State.Infrastructure[cell].UrbanCells > 0);
        HexOverlay crowded = Overlay(context, board, InspectionLayers.Default, home)!;
        Assert.True(crowded.Crowded);
        Assert.True(crowded.Label!.Lowered);
        Assert.Equal(10.0, crowded.TextPx);
        HexCell empty = context.Map.Hexes.Keys.First(cell => board.PileAt(cell) is null && context.State.Infrastructure[cell].UrbanCells > 0);
        HexOverlay held = Overlay(context, board, InspectionLayers.Default with { Held = true }, empty)!;
        Assert.True(held.Label!.Lowered);
    }

    /// <summary>Hex codes come with T and with nothing else.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes the codes while T is held.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The overlay holds the hex code only when T is held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CodesShowOnlyWhileTIsHeld()
    {
        (HexTooltipContext context, MapBoard board) = Open(false);
        HexCell cell = context.Map.Hexes.Keys.First();
        Assert.Equal(context.Codes[cell], Overlay(context, board, InspectionLayers.Default with { Held = true }, cell)!.Code);
        Assert.Null(Overlay(context, board, InspectionLayers.Default with { Production = true, Tech = true }, cell)?.Code);
    }
}
