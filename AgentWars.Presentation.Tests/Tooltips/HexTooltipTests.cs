using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Tooltips;

/// <summary>Checks the words of a hex tooltip against the reference.</summary>
/// <remarks>
/// <para>Purpose: Electron's tooltip has fixed sections, an order, and rules for what is left out.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each section reads as the reference writes it, and fog hides what it hides there.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class HexTooltipTests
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
    public HexTooltipTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes the context of seat 1 on the opening of Western Europe.</summary>
    /// <remarks>
    /// <para>Purpose: Every test starts from the same opening.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A context whose state is the seat's own planning state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fog">Whether fog is on.</param>
    /// <param name="change">A change to the match's settings, or null.</param>
    private HexTooltipContext Open(bool fog, Func<MatchState, MatchState>? change = null)
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, fog, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchState planned = PlanningState.From(map, OpeningMatch.ViewOf(map, state, 1));
        return new HexTooltipContext(map, change is null ? planned : change(planned), new SeatId(1), HexCodes.For(map));
    }

    /// <summary>Gives the text of a hex's tooltip as one line per section.</summary>
    /// <remarks>
    /// <para>Purpose: The tests compare words, not runs.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The lines without the gaps between them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The context.</param>
    /// <param name="cell">The hex.</param>
    private static string[] Lines(HexTooltipContext context, HexCell cell) =>
        [.. HexTooltip.Describe(context, cell)!.PlainText().Split('\n').Where(line => line.Length > 0)];

    /// <summary>Finds a hex of the map by a rule.</summary>
    /// <remarks>
    /// <para>Purpose: The tests pick hexes by what they hold, not by code.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The first hex in cell order that passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The context.</param>
    /// <param name="rule">The rule.</param>
    private static HexCell Find(HexTooltipContext context, Func<StrategicHex, bool> rule) => context.Map.Hexes.Values.First(rule).Cell;

    /// <summary>The home hex of the viewer reads Human (home).</summary>
    /// <remarks>
    /// <para>Purpose: The reference ends the line with home when the controller is the home seat.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The Control line reads Control: Human (home).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatsOwnHomeNamesItsHomeAndItsController()
    {
        HexTooltipContext context = Open(true);
        HexCell home = context.State.Seats[0].Home.Hexes[0];
        Assert.Contains("Control: Human (home)", Lines(context, home));
    }

    /// <summary>A home held by another side names both.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes the controller and then the home.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The line reads Control: X (Human home).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherControllerOfAHomeNamesBothSides()
    {
        HexTooltipContext context = Open(true);
        HexCell home = context.State.Seats[0].Home.Hexes[0];
        string ai = SideNames.Of(context.Map, context.State.Seats[1]);
        HexTooltipContext taken = context with { State = context.State with { Control = context.State.Control.SetItem(home, Owner.Of(new SeatId(2))) } };
        Assert.Contains($"Control: {ai} (Human home)", Lines(taken, home));
    }

    /// <summary>Two homes on one hex are both listed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference lists every home in seat order, the controller included.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The line ends (Human & X homes).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OverlappingHomesAreListedInSeatOrder()
    {
        HexTooltipContext context = Open(true);
        HexCell shared = context.State.Seats[0].Home.Hexes[0];
        MatchSeat second = context.State.Seats[1];
        MatchState state = context.State with { Seats = context.State.Seats.SetItem(1, second with { Home = second.Home with { Hexes = second.Home.Hexes.Add(shared) } }) };
        string ai = SideNames.Of(context.Map, second);
        Assert.Contains($"Control: Human (Human & {ai} homes)", Lines(context with { State = state }, shared));
    }

    /// <summary>A hex that nobody holds reads Neutral in sight and Unknown out of sight.</summary>
    /// <remarks>
    /// <para>Purpose: Fog never reveals ownership the viewer has not earned.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Neutral where the viewer sees, Unknown where it does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NeutralAndUnknownControl()
    {
        HexTooltipContext context = Open(true);
        HexTooltipContext open = Open(false);
        HexCell far = Find(context, hex => hex.Role == HexRole.Sea && !context.State.Control.ContainsKey(hex.Cell) && !context.IsVisible(hex.Cell));
        Assert.Contains("Control: Unknown", Lines(context, far));
        Assert.Contains("Control: Neutral", Lines(open, far));
    }

    /// <summary>A held hex out of sight reads Unknown.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows a controller only where the viewer sees the hex, unless the hex is a home.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Unknown under fog, and the controller without it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHeldHexOutOfSightReadsUnknown()
    {
        HexTooltipContext context = Open(true);
        HexCell far = Find(context, hex => hex.Role == HexRole.Sea && !context.IsVisible(hex.Cell) && !context.State.Seats.Any(seat => seat.Home.Hexes.Contains(hex.Cell)));
        MatchState state = context.State with { Control = context.State.Control.SetItem(far, Owner.Of(context.State.Seats[1].Id)) };
        Assert.Contains("Control: Unknown", Lines(context with { State = state }, far));
        HexTooltipContext open = Open(false);
        Assert.DoesNotContain("Control: Unknown", Lines(open with { State = open.State with { Control = open.State.Control.SetItem(far, Owner.Of(open.State.Seats[1].Id)) } }, far));
    }

    /// <summary>Production shows the hex's urban count, or none.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes the production sign and the count, or (none).</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A city hex shows the sign and a count; a sea hex shows none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ProductionShowsTheCurrentCountAndNoneOtherwise()
    {
        HexTooltipContext context = Open(false);
        HexCell city = Find(context, hex => hex.Infrastructure.UrbanCells > 0 && hex.Role != HexRole.NeutralBorder);
        HexCell sea = Find(context, hex => hex.Infrastructure.UrbanCells == 0);
        Assert.Contains($"Production: ⚒︎{context.State.Infrastructure[city].UrbanCells} / turn", Lines(context, city));
        Assert.Contains("Production: (none)", Lines(context, sea));
    }

    /// <summary>A large count is grouped the same under another culture.</summary>
    /// <remarks>
    /// <para>Purpose: The text a player reads must not change with the machine's culture.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A thousand reads 1,000 under de-DE.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NumbersIgnoreTheCurrentCulture()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            HexTooltipContext context = Open(false);
            HexCell city = Find(context, hex => hex.Infrastructure.UrbanCells > 0 && hex.Role != HexRole.NeutralBorder);
            MatchState state = context.State with { Infrastructure = context.State.Infrastructure.SetItem(city, context.State.Infrastructure[city] with { UrbanCells = 1234 }) };
            Assert.Contains("Production: ⚒︎1,234 / turn", Lines(context with { State = state }, city));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    /// <summary>The Fortified line counts fortified cells of the intact ones.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes N of M city cell or city cells, and fog hides it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One of one is singular; one of several is plural; an unexplored hex shows nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FortifiedNamesCountsAndNouns()
    {
        HexTooltipContext context = Open(false);
        HexCell city = Find(context, hex => hex.Infrastructure.UrbanCells > 1);
        ImmutableArray<HexCell> cells = [.. HexGrid.Children(city, context.Map.Profile.Resolutions.Tactical).Where(cell => context.Map.TacticalCells.TryGetValue(cell, out TacticalCell found) && found.IsUrban).Order()];
        MatchState one = context.State with { FortifiedCells = context.State.FortifiedCells.SetItem(city, [cells[0]]) };
        Assert.Contains($"Fortified: 1 of {cells.Length} city cells", Lines(context with { State = one }, city));
        Assert.DoesNotContain(Lines(context, city), line => line.StartsWith("Fortified", StringComparison.Ordinal));
        HexTooltipContext fogged = Open(true);
        HexCell unseen = Find(fogged, hex => hex.Infrastructure.UrbanCells > 1 && !fogged.IsExplored(hex.Cell));
        MatchState hidden = fogged.State with { FortifiedCells = fogged.State.FortifiedCells.SetItem(unseen, [HexGrid.Children(unseen, fogged.Map.Profile.Resolutions.Tactical).Order().First()]) };
        Assert.DoesNotContain(Lines(fogged with { State = hidden }, unseen), line => line.StartsWith("Fortified", StringComparison.Ordinal));
    }

    /// <summary>The Tech line names Basic or Advanced from the printed count.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows it only with the tech bonus on, and a hex with no printed city has none.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both tiers appear with the bonus on, and none with it off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TechNamesTheTierOfThePrintedCount()
    {
        HexTooltipContext context = Open(false);
        int threshold = context.Map.Profile.Rules.AdvancedMinUrbanCells;
        HexCell basic = Find(context, hex => hex.Infrastructure.UrbanCells is > 0 && hex.Infrastructure.UrbanCells < threshold);
        HexCell advanced = Find(context, hex => hex.Infrastructure.UrbanCells >= threshold);
        MatchState on = context.State with { Settings = context.State.Settings with { Bonuses = MatchBonuses.Default } };
        Assert.Contains("Tech: Basic", Lines(context with { State = on }, basic));
        Assert.Contains("Tech: Advanced", Lines(context with { State = on }, advanced));
        Assert.DoesNotContain(Lines(context, advanced), line => line.StartsWith("Tech", StringComparison.Ordinal));
    }

    /// <summary>The Features line counts airports and seaports of a hex that the viewer explored.</summary>
    /// <remarks>
    /// <para>Purpose: The reference hides infrastructure that fog has not shown.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A visible hex lists counts; an unexplored one has no line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FeaturesNameCountsOfAnExploredHex()
    {
        HexTooltipContext open = Open(false);
        HexCell port = Find(open, hex => hex.Infrastructure.Seaports > 0 && hex.Infrastructure.Airports == 0 && (hex.HasSeaAccess || hex.Terrain is TerrainKind.Coastal or TerrainKind.Water));
        Assert.Contains($"Features: Seaports ({open.Map.Hexes[port].Infrastructure.Seaports})", Lines(open, port));
        HexTooltipContext fogged = Open(true);
        HexCell unseen = Find(fogged, hex => hex.Infrastructure.Seaports > 0 && !fogged.IsExplored(hex.Cell));
        Assert.DoesNotContain(Lines(fogged, unseen), line => line.StartsWith("Features", StringComparison.Ordinal));
    }

    /// <summary>A land seaport with no sea next to it reads "Seaports (no sea access)".</summary>
    /// <remarks>
    /// <para>Purpose: The reference's document gives that wording and its code never showed it on the strategic map, so the port shows it, by the user's decision. A coastal hex never reads it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The wording replaces the count for a land seaport with no sea access, and the count stays for the same hex when it has access.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeaportWithNoSeaAccessReadsSoInPlaceOfItsCount()
    {
        HexTooltipContext open = Open(false);
        HexCell hex = Find(open, candidate => candidate.Infrastructure.Seaports > 0 && candidate.Terrain is not (TerrainKind.Coastal or TerrainKind.Water));
        StrategicHex stranded = open.Map.Hexes[hex] with { HasSeaAccess = false };
        StrategicHex reached = open.Map.Hexes[hex] with { HasSeaAccess = true };

        IReadOnlyList<string> without = Lines(open with { Map = open.Map with { Hexes = open.Map.Hexes.SetItem(hex, stranded) } }, hex);
        IReadOnlyList<string> with = Lines(open with { Map = open.Map with { Hexes = open.Map.Hexes.SetItem(hex, reached) } }, hex);

        Assert.Contains(without, line => line.StartsWith("Features:", StringComparison.Ordinal) && line.Contains("Seaports (no sea access)", StringComparison.Ordinal));
        Assert.Contains(with, line => line.StartsWith("Features:", StringComparison.Ordinal) && line.Contains($"Seaports ({open.Map.Hexes[hex].Infrastructure.Seaports})", StringComparison.Ordinal));
    }

    /// <summary>The Terrain line gives each kind's share, with a chip.</summary>
    /// <remarks>
    /// <para>Purpose: The reference names up to three kinds, each with its rounded percent.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The shares are whole percents of the kinds named, and each run has a chip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TerrainNamesTheMixWithShares()
    {
        HexTooltipContext context = Open(false);
        HexCell hex = Find(context, candidate => candidate.Terrain == TerrainKind.Plains && candidate.Infrastructure.UrbanCells > 0);
        string line = Lines(context, hex).Single(text => text.StartsWith("Terrain:", StringComparison.Ordinal));
        Assert.Matches(@"^Terrain: [A-Z][a-z]+ \(\d+%\)(, [A-Z][a-z]+ \(\d+%\))*(, Other \(\d+%\))?$", line);
        TipText tip = HexTooltip.Describe(context, hex)!;
        Assert.Contains(tip.Lines.SelectMany(runs => runs), run => run.Icon is >= TipIcon.SwatchWater and <= TipIcon.SwatchArctic);
    }

    /// <summary>The Weather line shows an icon and a word.</summary>
    /// <remarks>
    /// <para>Purpose: The reference omits it with the bonus off and on an unexplored hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The word is the core's weather for the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WeatherShowsOnlyWithTheBonusOnAnExploredHex()
    {
        HexTooltipContext context = Open(false);
        HexCell hex = Find(context, candidate => context.Map.Weather.ContainsKey(candidate.Cell));
        Assert.DoesNotContain(Lines(context, hex), line => line.StartsWith("Weather", StringComparison.Ordinal));
        foreach (BonusLevel level in new[] { BonusLevel.Low, BonusLevel.High })
        {
            MatchState on = context.State with { Settings = context.State.Settings with { Bonuses = MatchBonuses.Default with { Weather = level, StartMonth = 1 } } };
            WeatherState expected = WeatherRules.StateAt(context.Map, hex, on.TurnNumber, 1);
            Assert.Contains($"Weather: {expected}", Lines(context with { State = on }, hex));
        }

        HexTooltipContext fogged = Open(true, state => state with { Settings = state.Settings with { Bonuses = MatchBonuses.Default } });
        HexCell unseen = Find(fogged, candidate => !fogged.IsExplored(candidate.Cell));
        Assert.DoesNotContain(Lines(fogged, unseen), line => line.StartsWith("Weather", StringComparison.Ordinal));
    }

    /// <summary>The Effects line names the armor stop and the cover.</summary>
    /// <remarks>
    /// <para>Purpose: The reference leads a rugged, arctic or city hex with Armored Movement, then cover clauses.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A mountain hex reads its stop and ground cover; plain open land has no line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EffectsLeadWithTheArmorStopThenCover()
    {
        HexTooltipContext context = Open(false);
        HexCell stop = Find(context, hex => hex.Traits.EndsArmorMove && hex.Terrain != TerrainKind.Water);
        Assert.Matches(@"^Effects: Armored Movement(, Ground & Naval Cover)?(, Air Cover)?$", Lines(context, stop).Single(text => text.StartsWith("Effects", StringComparison.Ordinal)));
        HexCell plain = Find(context, hex => hex.Terrain == TerrainKind.Plains && !hex.Traits.EndsArmorMove && !hex.Traits.IsRugged);
        Assert.DoesNotContain(Lines(context, plain), line => line.StartsWith("Effects", StringComparison.Ordinal));
        TipText tip = HexTooltip.Describe(context, stop)!;
        Assert.Contains(tip.Lines.SelectMany(runs => runs), run => run.Icon == TipIcon.DoubleDown);
    }

    /// <summary>The sections follow Electron's order.</summary>
    /// <remarks>
    /// <para>Purpose: Control, Production, Fortified, Tech, Features, Terrain, Weather, Effects.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Their labels appear in that order, after a heading line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SectionsComeInTheReferencesOrder()
    {
        HexTooltipContext context = Open(false, state => state with { Settings = state.Settings with { Bonuses = MatchBonuses.Default } });
        HexCell hex = Find(context, candidate => candidate.Infrastructure.UrbanCells > 0 && candidate.Infrastructure.Seaports > 0 && candidate.Traits.EndsArmorMove);
        MatchState fortified = context.State with { FortifiedCells = context.State.FortifiedCells.SetItem(hex, [HexGrid.Children(hex, context.Map.Profile.Resolutions.Tactical).Order().First()]) };
        string[] labels = [.. Lines(context with { State = fortified }, hex).Select(line => line.Split(':')[0])];
        string[] wanted = ["Control", "Production", "Fortified", "Tech", "Features", "Terrain", "Weather", "Effects"];
        int[] at = [.. wanted.Select(label => Array.FindIndex(labels, found => found.EndsWith(label, StringComparison.Ordinal)))];
        Assert.All(at, index => Assert.True(index >= 0));
        Assert.Equal(at.Order(), at);
    }

    /// <summary>The first line has the bold hex code and the place caption.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes (CODE) in bold and then the caption with its flags.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The first run is the code in bold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheHeadingCarriesTheCodeAndTheCaption()
    {
        HexTooltipContext context = Open(false);
        HexCell hex = Find(context, candidate => context.Map.Places.ContainsKey(candidate.Cell) && context.Map.Places[candidate.Cell].Caption.Any(part => part.FlagCode is not null));
        TipText tip = HexTooltip.Describe(context, hex)!;
        Assert.Equal(new TipRun($"({context.Codes[hex]})", TipRunStyle.Bold), tip.Lines[0][0]);
        Assert.Contains(tip.Lines[0], run => run.FlagCode is not null);
    }

    /// <summary>A cell that is not a hex of the map has no tooltip.</summary>
    /// <remarks>
    /// <para>Purpose: A failed lookup never invents a name.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The description is null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexOffTheMapHasNoTooltip()
    {
        HexTooltipContext context = Open(false);
        HexCell onMap = Find(context, hex => true);
        Assert.Null(HexTooltip.Describe(context, HexGrid.Parent(onMap, 0)));
    }
}
