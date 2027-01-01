using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Checks the Bonuses tip of a unit and the place and chips of the selection panel.</summary>
/// <remarks>
/// <para>Purpose: The reference writes the tip and the chips by fixed rules, and shows the tip only where the birth is known.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each bonus option adds or removes its row, an unknown birth has no tip, and the chips read as the reference writes them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class UnitBonusTipsTests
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
    public UnitBonusTipsTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes the view of seat 1 on the opening of Western Europe with the given bonuses.</summary>
    /// <remarks>
    /// <para>Purpose: Every test starts from the same opening.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The map and the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bonuses">The match's bonuses.</param>
    private (GameMap Map, MatchView View) Open(MatchBonuses bonuses)
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        state = state with { Settings = state.Settings with { Bonuses = bonuses } };
        return (map, OpeningMatch.ViewOf(map, state, 1));
    }

    /// <summary>Gives the words of a tip, one line each.</summary>
    /// <remarks>
    /// <para>Purpose: The tests compare words.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tip">The tip.</param>
    private static string[] Lines(TipText? tip) => [.. tip!.Lines.Select(line => string.Concat(line.Select(run => run.Text)))];

    /// <summary>Makes the context of seat 1 on the opening, with the weather and tech bonuses on.</summary>
    /// <remarks>
    /// <para>Purpose: The chips read the same sources as the hex tooltip.</para>
    /// <para>When to use: By the chip tests.</para>
    /// <para>Expected outcome: A context.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fog">Whether fog is on.</param>
    private HexTooltipContext Context(bool fog)
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, fog, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchState planned = PlanningState.From(map, OpeningMatch.ViewOf(map, state, 1));
        planned = planned with { Settings = planned.Settings with { Bonuses = MatchBonuses.Default with { Weather = BonusLevel.Low, Tech = BonusLevel.Low, StartMonth = 1 } } };
        return new HexTooltipContext(map, planned, new SeatId(1), HexCodes.For(map));
    }

    /// <summary>A unit of the viewer names itself and lists a row for each bonus that is on.</summary>
    /// <remarks>
    /// <para>Purpose: Electron writes Unit, DOB, then Bonuses with Origin, Terrain, Weather and Tech.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The head lines come first, then the four rows in the reference order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOwnUnitHasANameLineAndBonusRowsForEveryOptionThatIsOn()
    {
        (GameMap map, MatchView view) = Open(MatchBonuses.Default with { Origin = BonusLevel.Low, Terrain = BonusLevel.Low, Weather = BonusLevel.Low, Tech = BonusLevel.Low, StartMonth = 1 });
        UnitId unit = view.Own.Units.First(candidate => candidate.BirthCell is not null && candidate.BirthPlace is not null).Id;
        string[] lines = Lines(new UnitBonusTips(map, view).For(unit));
        Assert.StartsWith("Unit: ", lines[0], StringComparison.Ordinal);
        Assert.StartsWith("DOB: ", lines[1], StringComparison.Ordinal);
        int bonuses = Array.IndexOf(lines, "Bonuses:");
        Assert.True(bonuses > 1);
        Assert.StartsWith("Origin: ", lines[bonuses + 1], StringComparison.Ordinal);
        Assert.StartsWith("Terrain: ", lines[bonuses + 2], StringComparison.Ordinal);
        Assert.Contains(lines, line => line.StartsWith("Tech: ", StringComparison.Ordinal));
    }

    /// <summary>Each bonus option that is off takes its row out of the tip.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes a row only for an option that is on.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: With every option off the tip says None under Bonuses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOptionThatIsOffLeavesOutItsRow()
    {
        (GameMap map, MatchView view) = Open(MatchBonuses.Off);
        UnitId unit = view.Own.Units.First(candidate => candidate.BirthCell is not null).Id;
        string[] lines = Lines(new UnitBonusTips(map, view).For(unit));
        Assert.Equal("None", lines[Array.IndexOf(lines, "Bonuses:") + 1]);
        (_, MatchView terrainOnly) = Open(MatchBonuses.Off with { Terrain = BonusLevel.Low });
        string[] one = Lines(new UnitBonusTips(map, terrainOnly).For(unit));
        Assert.Single(one, line => line.StartsWith("Terrain: ", StringComparison.Ordinal));
        Assert.DoesNotContain(one, line => line.StartsWith("Origin: ", StringComparison.Ordinal) || line == "None");
    }

    /// <summary>A battle sub-unit takes its identity and birth facts from its parent, and has none when the parent has none.</summary>
    [Fact]
    public void ASubUnitHasItsParentsFacts()
    {
        (GameMap map, MatchView view) = Open(MatchBonuses.Off);
        var tips = new UnitBonusTips(map, view);
        OwnUnit own = view.Own.Units.First(candidate => candidate.BirthCell is not null);
        SeenUnit other = view.OtherUnits.First();

        (UnitIdentity? identity, BirthFacts? birth) = tips.FactsForSubUnit(new SubUnit(new SubUnitId(own.Id, 2), Owner.Of(view.Seat), own.Id.Type, own.Cell));

        Assert.Equal(UnitLabels.Of(own.Id), identity?.Name);
        Assert.NotNull(birth);
        Assert.Equal((null, null), tips.FactsForSubUnit(new SubUnit(new SubUnitId(other.Id, 1), other.Owner, other.Id.Type, other.Cell)));
    }

    /// <summary>A unit that the view says nothing about has no tip, whatever part of its row the pointer rests on.</summary>
    /// <remarks>
    /// <para>Purpose: The whole row of the stack callout shows this tip, so it must not hold more than the viewer was sent.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A tip for the viewer's own unit with no bonus and no damage, and none for a unit of another side that has no birth record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAUnitThatTheViewerKnowsAboutHasATip()
    {
        (GameMap map, MatchView view) = Open(MatchBonuses.Off);
        var tips = new UnitBonusTips(map, view);
        OwnUnit own = view.Own.Units.First(candidate => candidate.BirthCell is not null);
        Assert.Equal(0, own.StepsLost);

        Assert.NotNull(tips.For(own.Id));
        Assert.Null(tips.For(view.OtherUnits.First().Id));
    }

    /// <summary>A unit whose birth area is unknown has no Origin row.</summary>
    /// <remarks>
    /// <para>Purpose: The reference leaves the row out when the place label is empty.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The terrain row stays and the origin row goes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitWithoutABirthPlaceHasNoOriginRow()
    {
        (GameMap map, MatchView view) = Open(MatchBonuses.Default with { Origin = BonusLevel.Low, Terrain = BonusLevel.Low });
        OwnUnit own = view.Own.Units.First(candidate => candidate.BirthCell is not null);
        MatchView changed = view with { Own = view.Own with { Units = [own with { BirthPlace = null }] } };
        string[] lines = Lines(new UnitBonusTips(map, changed).For(own.Id));
        Assert.DoesNotContain(lines, line => line.StartsWith("Origin: ", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.StartsWith("Terrain: ", StringComparison.Ordinal));
    }

    /// <summary>A hired unit adds the Mercenary line with its upkeep.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows the upkeep to the owner.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The line reads Mercenary with an amount and /turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHiredUnitHasAMercenaryLine()
    {
        (GameMap map, MatchView view) = Open(MatchBonuses.Off);
        OwnUnit own = view.Own.Units.First(candidate => candidate.BirthCell is not null && candidate.Id.Type == UnitType.Infantry);
        MatchView changed = view with { Own = view.Own with { Units = [own with { IsMercenary = true }] } };
        string[] lines = Lines(new UnitBonusTips(map, changed).For(own.Id));
        Assert.Contains(lines, line => line.StartsWith("Mercenary: ¤", StringComparison.Ordinal) && line.EndsWith("/turn", StringComparison.Ordinal));
        Assert.DoesNotContain(Lines(new UnitBonusTips(map, view).For(own.Id)), line => line.StartsWith("Mercenary", StringComparison.Ordinal));
    }

    /// <summary>Only the viewer s own units with a known birth have a tip.</summary>
    /// <remarks>
    /// <para>Purpose: The view does not tell where another side s unit was born, and a last-seen marker has no tip in Electron either.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Other units and unknown ids give null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitOfAnotherSideAndAUnitWithoutABirthHaveNoTip()
    {
        (GameMap map, MatchView view) = Open(MatchBonuses.Default);
        var tips = new UnitBonusTips(map, view);
        Assert.All(view.OtherUnits, unit => Assert.Null(tips.For(unit.Id)));
        OwnUnit own = view.Own.Units[0];
        MatchView changed = view with { Own = view.Own with { Units = [own with { BirthCell = null }] } };
        Assert.Null(new UnitBonusTips(map, changed).For(own.Id));
        Assert.Null(BonusesTip.Describe(null, MatchBonuses.Default));
    }

    /// <summary>The weather, tech and production chips follow the terrain chip.</summary>
    /// <remarks>
    /// <para>Purpose: The reference builds terrain, weather, tech, production and home, each only where it applies.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A city of the viewer shows its terrain, weather, tech and production chips in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheChipsComeInTheReferencesOrder()
    {
        HexTooltipContext context = Context(false);
        HexCell city = context.Map.Hexes.Values.First(hex => hex.Infrastructure.UrbanCells > 0 && hex.Role != HexRole.NeutralBorder && context.State.Infrastructure.ContainsKey(hex.Cell)).Cell;
        ImmutableArray<PanelChip> facts = SelectionPlace.Facts(context, city);
        Assert.Equal(["weather", "tech", "production"], facts.Select(chip => chip.Kind));
        Assert.EndsWith("/turn", facts[2].Text, StringComparison.Ordinal);
        Assert.StartsWith("⚒︎", facts[2].Text, StringComparison.Ordinal);
        Assert.NotEqual(TipIcon.None, facts[0].Icon);
    }

    /// <summary>The neutral border shows no production and an unexplored hex no weather.</summary>
    /// <remarks>
    /// <para>Purpose: The reference leaves production off the border and hides what the viewer has not explored.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No production chip on the border, and no weather chip under the fog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNeutralBorderHasNoProductionChipAndAnUnexploredHexNoWeatherChip()
    {
        HexTooltipContext context = Context(false);
        HexCell border = context.Map.Hexes.Values.First(hex => hex.Role == HexRole.NeutralBorder).Cell;
        Assert.DoesNotContain(SelectionPlace.Facts(context, border), chip => chip.Kind == "production");
        HexTooltipContext fogged = Context(true);
        HexCell hidden = fogged.Map.Hexes.Keys.First(cell => !fogged.IsExplored(cell));
        Assert.DoesNotContain(SelectionPlace.Facts(fogged, hidden), chip => chip.Kind == "weather");
    }

    /// <summary>With the weather and tech bonuses off their chips are left out.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows them only while the options are on.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Neither chip shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBonusOptionsTurnTheWeatherAndTechChipsOff()
    {
        HexTooltipContext context = Context(false);
        HexTooltipContext off = context with { State = context.State with { Settings = context.State.Settings with { Bonuses = MatchBonuses.Off } } };
        HexCell city = off.Map.Hexes.Values.First(hex => hex.Infrastructure.UrbanCells > 0 && hex.Role != HexRole.NeutralBorder).Cell;
        Assert.DoesNotContain(SelectionPlace.Facts(off, city), chip => chip.Kind is "weather" or "tech");
    }

    /// <summary>The caption is the hex s place from the naming packs, or nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The reference writes the caption of the naming pack and no other.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A named hex has runs, and a hex without a caption has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCaptionNamesThePlaceAndNeverInventsOne()
    {
        HexTooltipContext context = Context(false);
        HexCell named = context.Map.Places.First(pair => pair.Value.CaptionText.Length > 0).Key;
        Assert.NotEmpty(SelectionPlace.Caption(context, named));
        HexCell unnamed = context.Map.Hexes.Keys.FirstOrDefault(cell => !context.Map.Places.ContainsKey(cell));
        if (unnamed != default)
        {
            Assert.Empty(SelectionPlace.Caption(context, unnamed));
        }
    }

    /// <summary>The icons of a row are the tip's bonuses, in the order tech, terrain, weather.</summary>
    /// <remarks>
    /// <para>Purpose: The callout must show a bonus only where the tip would.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A bonus that is off or has no fact has no icon, and each weather tag has its own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RowIconsFollowTheTipsRules()
    {
        var birth = new BirthFacts("Bayern", "DE-BY", TerrainKind.Forest, [WeatherState.Rain, WeatherState.Snow], true);
        MatchBonuses all = MatchBonuses.Default with { Tech = BonusLevel.Low, Terrain = BonusLevel.Low, Weather = BonusLevel.Low };

        Assert.Equal([TipIcon.TechAdvanced, TipIcon.SwatchForest, TipIcon.WeatherRain, TipIcon.WeatherSnow], BonusesTip.Icons(birth, all));
        Assert.Equal([TipIcon.SwatchForest], BonusesTip.Icons(birth, all with { Tech = BonusLevel.Off, Weather = BonusLevel.Off }));
        Assert.Equal([TipIcon.TechBasic], BonusesTip.Icons(new BirthFacts(null, null, null, [], false), all));
        Assert.Empty(BonusesTip.Icons(null, all));
    }
}
