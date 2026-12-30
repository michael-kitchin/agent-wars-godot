using AgentWars.Core.Edits;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Build;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Support;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;
using System.Collections.Immutable;

namespace AgentWars.Presentation.Tests.Build;

/// <summary>Checks what the hire panel shows, which hexes get a Hire marker, and the edits of the panel.</summary>
/// <remarks>
/// <para>Purpose: The panel ports the reference hire panel and its hex hire view for one seat.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each reason, shortage and list reads as the reference reads it, and the seat sees only what it may.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class HirePanelModelTests
{
    /// <summary>The seat that hires.</summary>
    private static readonly SeatId One = new(1);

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
    public HirePanelModelTests(MapFixture maps) => _maps = maps;

    /// <summary>Starts a match and gives seat 1 credits and a free hex with room for a few units.</summary>
    /// <remarks>
    /// <para>Purpose: Every test needs a hex that nobody holds, where mercenaries can be raised.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The map, the state, the hex and the seat's perspective.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fog">Whether fog of war is on.</param>
    private (GameMap Map, MatchState State, HexCell Hex, SeatPerspective View) Start(bool fog)
    {
        GameMap map = _maps.Map("western_europe");
        MatchState opening = OpeningMatch.Start(map, fog, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        HexCell hex = map.Hexes.Values.First(candidate => candidate.Role == HexRole.MemberLand && !opening.Seats.Any(seat => seat.Home.Hexes.Contains(candidate.Cell)) && !opening.Control.ContainsKey(candidate.Cell) && !opening.Units.Any(unit => unit.Cell == candidate.Cell)).Cell;
        int urban = (5 * BuildRules.UnitCost(map.Profile.Rules, PlainSettings.Off, UnitType.Infantry) / 2) + 1;
        MatchState state = opening with { Infrastructure = opening.Infrastructure.SetItem(hex, new HexInfrastructure(urban, 0, 0)) };
        state = state.WithSeat(One, own => own with { Credits = 1000 });
        return (map, state, hex, SeatPerspective.For(map, state, One));
    }

    /// <summary>Makes the panel model for a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Every test reads a model.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The state.</param>
    /// <param name="view">The seat's perspective.</param>
    /// <param name="hex">The hex.</param>
    private static HirePanelModel Panel(GameMap map, MatchState state, SeatPerspective view, HexCell hex) =>
        HirePanelModel.Create(map, state, view with { State = state }, hex, "AA", null)!;

    /// <summary>A free hex with production offers each type, priced in production and credits.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lists the types that fit the capacity and the credits.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The options hold the types with labels like Infantry (price).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFreeHexOffersTheTypesItCanRaiseWithTheirPrices()
    {
        (GameMap map, MatchState state, HexCell hex, SeatPerspective view) = Start(false);
        HirePanelModel model = Panel(map, state, view, hex);
        Assert.True(model.Available);
        Assert.NotEmpty(model.Options);
        HireRaiseOption infantry = model.Options.First(option => option.Type == UnitType.Infantry);
        Assert.StartsWith("Infantry (" + BuildPopupTexts.ProductionSign, infantry.Label, StringComparison.Ordinal);
        Assert.Contains("/turn)", infantry.Label, StringComparison.Ordinal);
        Assert.Equal(state.Infrastructure[hex].UrbanCells * 2, model.CapacityLeft);
        Assert.Equal(1000, model.Credits);
        Assert.Null(model.Shortage);
    }

    /// <summary>With no credits the panel says all credits are allocated.</summary>
    /// <remarks>
    /// <para>Purpose: The reference replaces the type list with the shortage sentence.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No options, the sentence All credits allocated., and the panel still available.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoCreditsLeavesAShortageAndNoOptions()
    {
        (GameMap map, MatchState state, HexCell hex, SeatPerspective view) = Start(false);
        MatchState broke = state.WithSeat(One, own => own with { Credits = 0 });
        HirePanelModel model = Panel(map, broke, view, hex);
        Assert.Empty(model.Options);
        Assert.Equal(HireMessages.AllocatedCredits, model.Shortage);
        Assert.True(model.Available);
        Assert.Null(model.CapacityText);
    }

    /// <summary>Orders that use up the capacity leave a shortage and show the order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference counts the orders already placed against the hex capacity.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: All production capacity allocated., and one order row with its remove number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACapacityThatOrdersUsedUpLeavesAShortageAndTheOrder()
    {
        (GameMap map, MatchState state, HexCell hex, SeatPerspective view) = Start(false);
        var order = new HireOrder(7, HireKind.Raise, hex, UnitType.Infantry, 99, 0, null);
        MatchState ordered = state.WithSeat(One, own => own with { HireOrders = [order] });
        HirePanelModel model = Panel(map, ordered, view, hex);
        Assert.Equal(HireMessages.AllocatedCapacity, model.Shortage);
        HireOrderRow row = Assert.Single(model.Orders);
        Assert.Equal(7, row.Number);
        Assert.StartsWith("99 Infantry (", row.Label, StringComparison.Ordinal);
        Assert.Equal(new RemoveHireEdit(7), HireChange.Remove(row));
    }

    /// <summary>A hex in another side home says so and offers nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The reference refuses a hire in the home region of a side that is still in.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Unavailable holds the home-region sentence, and the panel is not available.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherSidesHomeCannotBeHiredIn()
    {
        (GameMap map, MatchState state, _, SeatPerspective view) = Start(false);
        HexCell home = state.Seats[1].Home.Hexes.First();
        HirePanelModel model = Panel(map, state, view, home);
        Assert.False(model.Available);
        Assert.Equal(HireMessages.OtherHome, model.Unavailable);
        Assert.Empty(model.Options);
    }

    /// <summary>With fog on, a hex the seat has not explored says so.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lets nothing be hired in the dark.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Unavailable holds the not-explored sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexTheSeatHasNotExploredIsRefused()
    {
        (GameMap map, MatchState state, _, SeatPerspective view) = Start(true);
        HexCell dark = map.Hexes.Keys.First(cell => !view.Explored.Contains(cell) && !state.Seats.Any(seat => seat.Home.Hexes.Contains(cell)));
        HirePanelModel model = Panel(map, state, view, dark);
        Assert.False(model.Available);
        Assert.Equal(HireMessages.NotExplored, model.Unavailable);
    }

    /// <summary>A Neutral unit in sight is offered for rehire until an order names it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference hides a unit that already has a rehire order.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A row with the unit and its price, then none once ordered, with the order shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANeutralUnitInSightCanBeRehiredOnce()
    {
        (GameMap map, MatchState state, HexCell hex, SeatPerspective view) = Start(false);
        var id = new UnitId(state.Seats[0].Code, UnitType.Infantry, 70);
        var neutral = new MatchUnit(id, Owner.Neutral, hex, new UnitOrigin(hex, null, TerrainKind.Plains, false), 70);
        MatchState withUnit = state with { Units = state.Units.Add(neutral) };
        HirePanelModel offered = Panel(map, withUnit, SeatPerspective.For(map, withUnit, One), hex);
        HireRehireRow row = Assert.Single(offered.Rehires);
        Assert.Equal(id, row.Unit);
        Assert.Equal(new PlaceHireEdit(HireKind.Rehire, hex, UnitType.Infantry, 1, id), HireChange.Rehire(offered, id));
        HireOrder order = new(3, HireKind.Rehire, hex, UnitType.Infantry, 1, 3, id);
        MatchState ordered = withUnit.WithSeat(One, own => own with { HireOrders = [order] });
        HirePanelModel after = Panel(map, ordered, SeatPerspective.For(map, ordered, One), hex);
        Assert.Empty(after.Rehires);
        Assert.Equal(id, Assert.Single(after.Orders).Unit);
    }

    /// <summary>A hidden enemy unit on the hex leaves the panel as it was.</summary>
    /// <remarks>
    /// <para>Purpose: The panel must read only what the seat knows, so a hidden unit does not block raising.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The panel offers the same types as without the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEnemyTheSeatCannotSeeDoesNotChangeThePanel()
    {
        (GameMap map, MatchState state, HexCell hex, SeatPerspective view) = Start(false);
        var enemy = new MatchUnit(new UnitId(state.Seats[1].Code, UnitType.Infantry, 90), Owner.Of(new SeatId(2)), hex, new UnitOrigin(hex, null, TerrainKind.Plains, false), 90);
        MatchState crowded = state with { Units = state.Units.Add(enemy) };
        HirePanelModel blind = HirePanelModel.Create(map, crowded, view with { State = crowded }, hex, null, null)!;
        HirePanelModel plain = Panel(map, state, view, hex);
        Assert.Equal(plain.Options.Select(option => option.Type), blind.Options.Select(option => option.Type));
        HirePanelModel seen = HirePanelModel.Create(map, crowded, SeatPerspective.For(map, crowded, One), hex, null, null)!;
        Assert.Empty(seen.Options);
    }

    /// <summary>The hire hexes are the explored hexes that can raise or rehire, and the hexes with orders.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lists them so each gets a marker.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The free hex is listed even with no credits, since the panel explains the shortage. Another side home is not listed, and a hex with an order stays listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyHexesThatOfferSomethingGetAHireEntry()
    {
        (GameMap map, MatchState state, HexCell hex, SeatPerspective view) = Start(false);
        ImmutableHashSet<HexCell> listed = HireEntries.Of(map, state, view);
        Assert.Contains(hex, listed);
        Assert.DoesNotContain(state.Seats[1].Home.Hexes.First(), listed);
        MatchState broke = state.WithSeat(One, own => own with { Credits = 0 });
        Assert.Contains(hex, HireEntries.Of(map, broke, SeatPerspective.For(map, broke, One)));
        var order = new HireOrder(1, HireKind.Raise, hex, UnitType.Infantry, 1, 0, null);
        MatchState ordered = broke.WithSeat(One, own => own with { HireOrders = [order] });
        Assert.Contains(hex, HireEntries.Of(map, ordered, SeatPerspective.For(map, ordered, One)));
    }

    /// <summary>The count field reads digits only and refuses anything outside 1 to 99.</summary>
    /// <remarks>
    /// <para>Purpose: The reference sends nothing for a bad count.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Numbers in range, and null otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACountIsReadAsWholeNumbersFromOneToNinetyNine()
    {
        Assert.Equal(5, HireChange.Count("5"));
        Assert.Equal(12, HireChange.Count("1x2"));
        Assert.Null(HireChange.Count(""));
        Assert.Null(HireChange.Count("0"));
        Assert.Null(HireChange.Count("100"));
    }

    /// <summary>A raise that does not fit is named before it is sent.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows the shortage under the type list.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Credits, capacity and both read as their sentences, and an order that fits reads as none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShortageIsNamedBeforeAnOrderIsSent()
    {
        (GameMap map, MatchState state, HexCell hex, SeatPerspective view) = Start(false);
        HirePanelModel model = Panel(map, state, view, hex);
        HireRaiseOption option = model.Options.First(row => row.Type == UnitType.Infantry);
        Assert.Null(HireChange.ShortageOf(model, option, 1));
        Assert.Equal(HireMessages.ShortProduction, HireChange.ShortageOf(model, option, 99));
        HirePanelModel poor = Panel(map, state.WithSeat(One, own => own with { Credits = option.Fee }), view, hex);
        Assert.Equal(HireMessages.ShortCredits, HireChange.ShortageOf(poor, option, 2));
        Assert.Equal(new PlaceHireEdit(HireKind.Raise, hex, UnitType.Infantry, 2, null), HireChange.Raise(model, option, 2));
    }

    /// <summary>The compact prices read as the reference writes them.</summary>
    /// <remarks>
    /// <para>Purpose: The type list, the rehire line and an order line share one spelling.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A fee above the upkeep shows its extra, and a plain fee shows only the upkeep.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PricesAreSpelledAsTheReferenceSpellsThem()
    {
        Assert.Equal("¤3/turn", HireTexts.HireCost(3, 3));
        Assert.Equal("¤3 + ¤3/turn", HireTexts.HireCost(6, 3));
        Assert.Equal(BuildPopupTexts.ProductionSign + "20 + ¤3/turn", HireTexts.RaiseCost(20, 3, 3));
        Assert.Equal("1st Infantry (¤3 + ¤3/turn)", HireTexts.RehireLine("1st Infantry", 6));
        Assert.Equal("Armor", HireTexts.TypeName(UnitType.Armor));
    }

    /// <summary>The popup remembers its tab for the last hex only.</summary>
    /// <remarks>
    /// <para>Purpose: The reference starts a new hex on Build.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The tab stays for the same hex and resets for another.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTabOfAHexIsRememberedUntilAnotherHexOpens()
    {
        (_, _, HexCell hex, _) = Start(false);
        HexCell other = HexGrid.Disk(hex, 1).First(cell => cell != hex);
        var memory = new BuildPopupTabMemory();
        Assert.Equal(BuildPopupTab.Build, memory.For(hex));
        memory.Remember(hex, BuildPopupTab.Hire);
        Assert.Equal(BuildPopupTab.Hire, memory.For(hex));
        Assert.Equal(BuildPopupTab.Build, memory.For(other));
        Assert.Equal(BuildPopupTab.Build, memory.For(hex));
    }

    /// <summary>A hire hex that cannot build has its own marker, and a build hex that can hire says so in its tip.</summary>
    /// <remarks>
    /// <para>Purpose: The reference swaps the marker face for a hire-only hex and names both jobs on a build hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The marker is a hire marker with the production text and the Hire Units tip, and the build marker reads Build/Hire Units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexThatOnlyHiresGetsAHireMarkerAndABuildHexGetsTheCombinedTip()
    {
        (GameMap map, MatchState state, HexCell hex, _) = Start(false);
        MatchView matchView = OpeningMatch.ViewOf(map, state, 1);
        MapBoard board = MapBoard.Create(map, matchView, One);
        var context = new HexTooltipContext(map, state, One, HexCodes.For(map));
        BuildMarker hire = Assert.Single(BuildMarkers.Of(context, new HashSet<HexCell>(), new HashSet<HexCell> { hex }), marker => marker.Cell == hex);
        Assert.True(hire.IsHire);
        Assert.Equal(HireTexts.MarkerTip, hire.Tip);
        Assert.StartsWith(BuildPopupTexts.ProductionSign, hire.Text, StringComparison.Ordinal);
        HexCell own = BuildMarkers.Of(context, new HashSet<HexCell>(), new HashSet<HexCell>())[0].Cell;
        BuildMarker both = BuildMarkers.Of(context, new HashSet<HexCell>(), new HashSet<HexCell> { own }).First(marker => marker.Cell == own);
        Assert.False(both.IsHire);
        Assert.Equal(HireTexts.BuildAndHireTip, both.Tip);
    }
}
