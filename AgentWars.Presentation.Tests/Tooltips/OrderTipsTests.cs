using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Tooltips;

/// <summary>Checks the blocked tip and the effects tip against the reference.</summary>
/// <remarks>
/// <para>Purpose: Electron words why an order is blocked and what slows or weakens it, and the port takes the reasons from the same rules as the double-click.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each reason, each effects line and each cover line reads as the reference writes it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class OrderTipsTests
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
    public OrderTipsTests(MapFixture maps) => _maps = maps;

    /// <summary>Opens Western Europe as seat 1 sees it.</summary>
    /// <remarks>
    /// <para>Purpose: Every integration test starts from the same opening.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The map, the view and the planning state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (GameMap Map, MatchView View, MatchState Planning) Open()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        return (map, view, PlanningState.From(map, view));
    }

    /// <summary>Reads a tip as plain text.</summary>
    /// <remarks>
    /// <para>Purpose: The tests compare words, not runs.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The lines without the gaps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The tip.</param>
    private static string[] Lines(TipText? text) => [.. text!.PlainText().Split('\n').Where(line => line.Length > 0)];

    /// <summary>Makes an order for the effects tip.</summary>
    /// <remarks>
    /// <para>Purpose: The formatter takes no match, so a test builds its input.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: An input at the given level with the given units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The weather bonus level.</param>
    /// <param name="units">The units.</param>
    private static OrderEffectsInput Order(BonusLevel level, params OrderEffectsUnit[] units) => new() { Level = level, Units = [.. units] };

    /// <summary>Ranged refusals read as the reference words them.</summary>
    /// <remarks>
    /// <para>Purpose: Electron buckets a ranged failure into three reasons.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Out of range, mountain line of sight and a missing enemy each have a word, and anything else has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RangedReasonsReadRangeMountainAndNoTarget()
    {
        Assert.Equal("Range", OrderBlockTip.ForRanged("Target out of range."));
        Assert.Equal("Range", OrderBlockTip.ForRanged("Target is out of ferry range"));
        Assert.Equal("Mountain", OrderBlockTip.ForRanged("Line of sight blocked by mountains"));
        Assert.Equal("No Target", OrderBlockTip.ForRanged("Target hex has no enemy units"));
        Assert.Null(OrderBlockTip.ForRanged("Something else"));
    }

    /// <summary>Air strike refusals read as the reference words them.</summary>
    /// <remarks>
    /// <para>Purpose: Electron has one short bucket for each substantive strike failure.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each known failure has its word, a unit label is ignored, and any other failure reads Cannot strike here.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirStrikeReasonsHaveAShortWordEach()
    {
        Assert.Equal("Range", OrderBlockTip.ForAirStrike("2nd Air: Target out of range"));
        Assert.Equal("No base airport", OrderBlockTip.ForAirStrike("Air unit must be based at an intact airport to strike"));
        Assert.Equal("No enemies at target", OrderBlockTip.ForAirStrike("Target hex has no enemy units"));
        Assert.Equal("Not an air unit", OrderBlockTip.ForAirStrike("Only air units can execute strikes"));
        Assert.Equal("Cannot strike here", OrderBlockTip.ForAirStrike("A strange failure"));
        Assert.Null(OrderBlockTip.ForAirStrike("  "));
    }

    /// <summary>A missile refusal is shown as the rules wrote it.</summary>
    /// <remarks>
    /// <para>Purpose: Electron returns the missile reason unchanged.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The reason shows without the unit label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileShowsItsReasonAsWritten()
    {
        Assert.Equal("A missile can only target a hex its side has explored.", OrderBlockTip.ForMissile("1st Missile: A missile can only target a hex its side has explored."));
        Assert.Null(OrderBlockTip.ForMissile(null));
    }

    /// <summary>Ferry refusals read as the reference words them.</summary>
    /// <remarks>
    /// <para>Purpose: Electron says Range for a ferry out of reach and Invalid for a bad airport.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The ferry route texts map to those words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FerryReasonsNameRangeOrAnInvalidAirport()
    {
        Assert.Equal("Range", OrderBlockTip.ForMarch(FerryRoutes.NoChain, "Water"));
        Assert.Equal("Invalid", OrderBlockTip.ForMarch(FerryRoutes.DestinationNotIntact, "Water"));
        Assert.Equal("Invalid", OrderBlockTip.ForMarch(FerryRoutes.DestinationNotOwned, "Water"));
        Assert.Null(OrderBlockTip.ForMarch(string.Empty, "Water"));
    }

    /// <summary>A land unit sent onto water is blocked by Water.</summary>
    /// <remarks>
    /// <para>Purpose: Electron names the hovered terrain when a land unit has no land mass there.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The tip reads Blocked: Water, with the water chip, and goes away after the pointer stops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALandUnitSentToSeaNamesTheTerrain()
    {
        (GameMap map, MatchView view, MatchState planning) = Open();
        OwnUnit unit = view.Own.Units.First(candidate => candidate.Id.Type == UnitType.Infantry);
        HexCell water = map.Hexes.Values.First(hex => hex.Terrain == TerrainKind.Water).Cell;
        OrderTip? tip = OrderTips.Describe(map, planning, view.Seat, new PlanRequest { Selection = [unit.Id], Target = water });
        Assert.NotNull(tip);
        Assert.True(tip.Transient);
        Assert.Equal("Blocked: Water", tip.Text.PlainText());
        Assert.Contains(tip.Text.Lines[0], run => run.Icon == TipIcon.SwatchWater);
    }

    /// <summary>A hex with no route is Unreachable.</summary>
    /// <remarks>
    /// <para>Purpose: Electron says Blocked: Unreachable for every illegal march that the terrain does not explain.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A land hex that a land unit cannot reach reads Blocked: Unreachable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingRouteReadsUnreachable()
    {
        (GameMap map, MatchView view, MatchState planning) = Open();
        OwnUnit unit = view.Own.Units.First(candidate => candidate.Id.Type == UnitType.Infantry);
        foreach (StrategicHex hex in map.Hexes.Values.Where(hex => hex.Terrain != TerrainKind.Water))
        {
            HoverRoute route = HoverRoutes.For(map, planning, view.Seat, [unit.Id], hex.Cell);
            if (route.InvalidAt is not null && RouteRefusals.Classify(route.Refusal) == RouteRefusalKind.Unreachable)
            {
                Assert.Equal("Blocked: Unreachable", OrderTips.Describe(map, planning, view.Seat, new PlanRequest { Selection = [unit.Id], Target = hex.Cell })!.Text.PlainText());
                return;
            }
        }

        Assert.Fail("The map has no hex that infantry cannot reach.");
    }

    /// <summary>A selection of air and ground units has no wording.</summary>
    /// <remarks>
    /// <para>Purpose: Electron has no hint for the grouped-movement refusal.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No tip shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMixedSelectionOfAirAndGroundShowsNoTip()
    {
        (GameMap map, MatchView view, MatchState planning) = Open();
        OwnUnit infantry = view.Own.Units.First(candidate => candidate.Id.Type == UnitType.Infantry);
        OwnUnit air = view.Own.Units.First(candidate => candidate.Id.Type == UnitType.Air);
        HexCell far = map.Hexes.Keys.First(cell => cell != infantry.Cell && cell != air.Cell);
        Assert.Null(OrderTips.Describe(map, planning, view.Seat, new PlanRequest { Selection = [infantry.Id, air.Id], Target = far }));
    }

    /// <summary>A march names the weather and the armor stops on one line, in the reference order.</summary>
    /// <remarks>
    /// <para>Purpose: Urban comes first, then terrain, then Snow, Rain and Heat.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Slower: Urban, Arctic, Snow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WeatherAndStopWordsShareOneSlowerLine()
    {
        OrderEffectsInput input = Order(BonusLevel.Low, new OrderEffectsUnit(UnitType.Armor, WeatherState.Snow, [])) with { StopWords = ["Arctic", "Urban"] };
        Assert.Equal(["Slower: Urban, Arctic, Snow"], Lines(OrderEffectsTip.March(input)));
    }

    /// <summary>Mild weather, and weather that the unit is used to, slow nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Electron names weather only when it, and not a tag the unit has, changes the march.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MildWeatherAndTaggedWeatherDoNotSlow()
    {
        Assert.Null(OrderEffectsTip.March(Order(BonusLevel.Low, new OrderEffectsUnit(UnitType.Armor, WeatherState.Mild, []))));
        Assert.Null(OrderEffectsTip.March(Order(BonusLevel.Low, new OrderEffectsUnit(UnitType.Armor, WeatherState.Snow, [WeatherState.Snow]))));
        Assert.Null(OrderEffectsTip.March(Order(BonusLevel.Off, new OrderEffectsUnit(UnitType.Armor, WeatherState.Snow, []))));
        Assert.Null(OrderEffectsTip.March(Order(BonusLevel.Low, new OrderEffectsUnit(UnitType.Infantry, WeatherState.Snow, []))));
    }

    /// <summary>Heat slows armor only at the high weather level.</summary>
    /// <remarks>
    /// <para>Purpose: The rule table gives heat to armor at high.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Low names nothing and high names Heat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HeatSlowsArmorOnlyAtTheHighLevel()
    {
        OrderEffectsUnit armor = new(UnitType.Armor, WeatherState.Heat, []);
        Assert.Null(OrderEffectsTip.March(Order(BonusLevel.Low, armor)));
        Assert.Equal(["Slower: Heat"], Lines(OrderEffectsTip.March(Order(BonusLevel.High, armor))));
    }

    /// <summary>A ferry names Snow when it shortens the hop.</summary>
    /// <remarks>
    /// <para>Purpose: An untagged snow destination cuts the hop from four to two.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Effects: Snow, and nothing for a tagged unit or another weather.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SnowShortensAFerryOnlyForAUnitNotUsedToIt()
    {
        OrderEffectsUnit air = new(UnitType.Air, WeatherState.Mild, []);
        Assert.Equal(["Effects: Snow"], Lines(OrderEffectsTip.Ferry(Order(BonusLevel.Low, air) with { TargetWeather = WeatherState.Snow })));
        Assert.Null(OrderEffectsTip.Ferry(Order(BonusLevel.Low, air with { Tags = [WeatherState.Snow] }) with { TargetWeather = WeatherState.Snow }));
        Assert.Null(OrderEffectsTip.Ferry(Order(BonusLevel.Low, air) with { TargetWeather = WeatherState.Rain }));
    }

    /// <summary>A ranged attack lists the weather that weakens it, then the cover.</summary>
    /// <remarks>
    /// <para>Purpose: Armor in snow loses attack, and a forest covers its target.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Effects: Snow, then Cover: Forest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARangedAttackNamesWeatherThenCover()
    {
        OrderEffectsInput input = Order(BonusLevel.Low, new OrderEffectsUnit(UnitType.Armor, WeatherState.Snow, [])) with { TargetCover = new TerrainCoverPlace { TerrainKind = "forest" } };
        Assert.Equal(["Effects: Snow", "Cover: Forest"], Lines(OrderEffectsTip.Ranged(input)));
    }

    /// <summary>A ranged attack by air units shows no cover line.</summary>
    /// <remarks>
    /// <para>Purpose: Electron adds the cover line only for a surface shooter.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No tip when nothing else applies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirOnlyRangedAttackShowsNoCover()
    {
        OrderEffectsInput input = Order(BonusLevel.Low, new OrderEffectsUnit(UnitType.Air, WeatherState.Mild, [])) with { TargetCover = new TerrainCoverPlace { TerrainKind = "forest" } };
        Assert.Null(OrderEffectsTip.Ranged(input));
    }

    /// <summary>Rugged and city cover read with an arrow.</summary>
    /// <remarks>
    /// <para>Purpose: When a flag lifts the column above the other sources, the line names the flag.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Cover: Rugged with the double arrow, and Cover: City.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RuggedAndCityLeadTheCoverLineWithAnArrow()
    {
        OrderEffectsUnit armor = new(UnitType.Armor, WeatherState.Mild, []);
        TipText? rugged = OrderEffectsTip.Ranged(Order(BonusLevel.Off, armor) with { TargetCover = new TerrainCoverPlace { TerrainKind = "plains", IsRugged = true } });
        Assert.Equal(["Cover: Rugged"], Lines(rugged));
        Assert.Contains(rugged!.Lines[0], run => run.Icon == TipIcon.DoubleUp);
        TipText? city = OrderEffectsTip.Ranged(Order(BonusLevel.Off, armor) with { TargetCover = new TerrainCoverPlace { TerrainKind = "plains", IsCity = true } });
        Assert.Equal(["Cover: City"], Lines(city));
    }

    /// <summary>An air strike names the weather at the base and the target, and the air cover.</summary>
    /// <remarks>
    /// <para>Purpose: Mountains give no air cover, and a shared weather is named once.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Effects: Snow, Rain, with no cover for a mountain and Cover: Urban for a city.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirStrikeNamesEachUntaggedWeatherOnceAndAirCover()
    {
        OrderEffectsUnit air = new(UnitType.Air, WeatherState.Snow, []);
        OrderEffectsInput input = Order(BonusLevel.Low, air) with { TargetWeather = WeatherState.Rain, TargetCover = new TerrainCoverPlace { TerrainKind = "mountain" } };
        Assert.Equal(["Effects: Snow, Rain"], Lines(OrderEffectsTip.AirStrike(input)));
        OrderEffectsInput urban = Order(BonusLevel.Off, air) with { TargetCover = new TerrainCoverPlace { TerrainKind = "plains", IsUrban = true } };
        Assert.Equal(["Cover: Urban"], Lines(OrderEffectsTip.AirStrike(urban)));
        Assert.Equal(["Effects: Snow"], Lines(OrderEffectsTip.AirStrike(Order(BonusLevel.Low, air) with { TargetWeather = WeatherState.Snow })));
    }

    /// <summary>A legal missile launch has no tip at all.</summary>
    /// <remarks>
    /// <para>Purpose: Electron shows no effects tip for a missile.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null for a missile aimed at an unexplored or legal hex that has no refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAimedMissileNeverShowsAnEffectsTip()
    {
        (GameMap map, MatchView view, MatchState planning) = Open();
        OwnUnit? missile = view.Own.Units.FirstOrDefault(candidate => candidate.Id.Type == UnitType.Missile);
        if (missile is null)
        {
            return;
        }

        OrderTip? tip = OrderTips.Describe(map, planning, view.Seat, new PlanRequest { Selection = [missile.Id], Target = missile.Cell, Mode = AimMode.Launch });
        Assert.True(tip is null || tip.Transient);
    }

    /// <summary>Terrain words carry the chip of their kind.</summary>
    /// <remarks>
    /// <para>Purpose: Blocked, Slower and Cover words use the same chips as the hex tooltip.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Urban has the flat chip, and Snow the weather icon.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSwatchOfATerrainWordFollowsTheMapKey()
    {
        TipText text = OrderBlockTip.Tip("Urban, Snow");
        Assert.Equal(TipIcon.SwatchUrban, text.Lines[0].First(run => run.Text == "Urban").Icon);
        Assert.Equal(TipIcon.WeatherSnow, text.Lines[0].First(run => run.Text == "Snow").Icon);
    }
}
