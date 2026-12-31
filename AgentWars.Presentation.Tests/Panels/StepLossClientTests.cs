using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests what the client shows of step losses and weather attrition.</summary>
/// <remarks>
/// <para>Purpose: Holds the option, the strength of units, the forecast and the odds, each silent with the option off.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Nothing new shows with step losses off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class StepLossClientTests
{
    private readonly MapFixture _maps;

    /// <summary>Takes the loaded maps.</summary>
    /// <param name="maps">The maps.</param>
    public StepLossClientTests(MapFixture maps) => _maps = maps;

    /// <summary>A match with one damaged infantry unit of seat 1 under snow with High weather.</summary>
    /// <param name="stepLosses">The option.</param>
    private (GameMap Map, MatchState State, MatchUnit Unit) Snowy(bool stepLosses)
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
        MatchUnit unit = state.Units.First(candidate => candidate.Owner == Owner.Of(new SeatId(1)) && candidate.Type == UnitType.Infantry && candidate.Carrier is null);
        HexCell plain = map.Hexes.Keys.Order().First(cell => WeatherRules.TagsFor(map, cell).IsEmpty);
        (HexCell snowy, int month) = map.Hexes.Keys.Order()
            .Where(cell => !state.Control.ContainsKey(cell) && map.Hexes[cell].Terrain != TerrainKind.Water)
            .SelectMany(cell => Enumerable.Range(1, 12).Select(month => (Cell: cell, Month: month)))
            .First(row => WeatherRules.StateAt(map, row.Cell, state.TurnNumber, row.Month) == WeatherState.Snow);
        MatchUnit moved = unit with { Cell = snowy, Origin = unit.Origin with { StrategicCell = plain } };
        state = state with
        {
            Units = [.. state.Units.Select(candidate => candidate.Id == unit.Id ? moved : candidate)],
            Settings = state.Settings with { StepLosses = stepLosses, Bonuses = state.Settings.Bonuses with { Weather = BonusLevel.High, StartMonth = month } },
        };
        return (map, state, moved);
    }

    /// <summary>The stack callout's row of a unit.</summary>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="unit">The unit.</param>
    private static CalloutRow Row(GameMap map, MatchState state, MatchUnit unit)
    {
        MatchView view = OpeningMatch.ViewOf(map, state, 1);
        MapBoard board = MapBoard.Create(map, view, new SeatId(1));
        UnitPile pile = board.PileAt(unit.Cell)!;
        return StackCalloutModel.Create(map, view, pile, UnitSelection.Of([]), new SeatId(1)).Rows.Single(row => row.Unit.Id == unit.Id);
    }

    /// <summary>The attrition line of a hex, or null.</summary>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="cell">The hex.</param>
    private static string? Attrition(GameMap map, MatchState state, HexCell cell)
    {
        var context = new HexTooltipContext(map, PlanningState.From(map, OpeningMatch.ViewOf(map, state, 1)), new SeatId(1), HexCodes.For(map));
        return HexTooltip.Describe(context, cell)!.PlainText().Split('\n').SingleOrDefault(line => line.StartsWith("Attrition", StringComparison.Ordinal));
    }

    /// <summary>The option is on by default and reaches the match's settings.</summary>
    [Fact]
    public void TheOptionIsOnByDefaultAndReachesTheSettings()
    {
        var options = new LobbyOptions();

        Assert.True(options.StepLosses);
        Assert.True(options.ToMatchSettings().StepLosses);
        Assert.False((options with { StepLosses = false }).ToMatchSettings().StepLosses);
        Assert.Contains(HostLobbySetup.Game(options), row => row.Key == "StepLosses");
        Assert.DoesNotContain(HostLobbySetup.Game(options with { StepLosses = false }), row => row.Key == "StepLosses");
    }

    /// <summary>A damaged, exposed unit shows its strength and the weather mark, only with the option on.</summary>
    [Fact]
    public void TheCalloutShowsStrengthAndTheExposedMark()
    {
        (GameMap map, MatchState state, MatchUnit unit) = Snowy(true);
        MatchState damaged = state with { Units = [.. state.Units.Select(row => row.Id == unit.Id ? row with { StepsLost = 1 } : row)] };

        CalloutRow whole = Row(map, state, unit);
        Assert.Equal(TipIcon.WeatherSnow, whole.WeatherMark);
        Assert.DoesNotContain("/", whole.Text, StringComparison.Ordinal);
        Assert.Equal(TipIcon.Check, whole.DamageMark);
        CalloutRow worn = Row(map, damaged, unit);
        Assert.Equal(whole.Text, worn.Text);
        Assert.Equal(TipIcon.Blocked, worn.DamageMark);
        Assert.Null(worn.WeatherMark);

        (GameMap plainMap, MatchState off, MatchUnit same) = Snowy(false);
        CalloutRow row = Row(plainMap, off, same);
        Assert.Null(row.WeatherMark);
        Assert.DoesNotContain("/", row.Text, StringComparison.Ordinal);
        Assert.Equal(TipIcon.None, row.DamageMark);
    }

    /// <summary>A damaged enemy unit's row carries its mark.</summary>
    [Fact]
    public void TheCalloutMarksADamagedEnemy()
    {
        (GameMap map, MatchState state, MatchUnit unit) = Snowy(true);
        MatchUnit enemy = state.Units.First(candidate => candidate.Owner == Owner.Of(new SeatId(2)) && candidate.Type == UnitType.Armor) with { Cell = unit.Cell, StepsLost = 2 };
        MatchState seen = state with { Units = [.. state.Units.Select(row => row.Id == enemy.Id ? enemy : row)], Settings = state.Settings with { FogOfWar = false } };

        Assert.Equal(TipIcon.BlockedDouble, Row(map, seen, enemy).DamageMark);
        MatchState lighter = seen with { Units = [.. seen.Units.Select(row => row.Id == enemy.Id ? enemy with { StepsLost = 1 } : row)] };
        Assert.Equal(TipIcon.YellowCross, Row(map, lighter, enemy).DamageMark);
    }

    /// <summary>The crosses count the steps lost, yellow while another hit can be taken and red when the next one destroys, and show nothing with step losses off.</summary>
    /// <param name="type">The unit type.</param>
    /// <param name="stepsLost">The steps lost.</param>
    /// <param name="mark">The mark with step losses on.</param>
    [Theory]
    [InlineData(UnitType.Armor, 0, TipIcon.Check)]
    [InlineData(UnitType.Armor, 1, TipIcon.YellowCross)]
    [InlineData(UnitType.Armor, 2, TipIcon.BlockedDouble)]
    [InlineData(UnitType.Naval, 1, TipIcon.YellowCross)]
    [InlineData(UnitType.Infantry, 1, TipIcon.Blocked)]
    [InlineData(UnitType.Air, 1, TipIcon.Blocked)]
    public void TheDamageMarkFollowsWhatTheUnitCanStillTake(UnitType type, int stepsLost, TipIcon mark)
    {
        var on = Snowy(true).State.Settings;

        Assert.Equal(mark, DamageMarks.Of(on, type, stepsLost));
        Assert.Equal(TipIcon.None, DamageMarks.Of(on with { StepLosses = false }, type, stepsLost));
    }

    /// <summary>The unit tip names strength, and the repair price of the viewer's damaged unit.</summary>
    [Fact]
    public void TheUnitTipNamesStrengthAndRepair()
    {
        string Tip(bool stepLosses, int lost)
        {
            (GameMap map, MatchState state, MatchUnit unit) = Snowy(stepLosses);
            state = state with { Units = [.. state.Units.Select(row => row.Id == unit.Id ? row with { StepsLost = lost } : row)] };
            return new UnitBonusTips(map, OpeningMatch.ViewOf(map, state, 1)).For(unit.Id)!.PlainText();
        }

        Assert.Contains("Strength: 2/2", Tip(true, 0), StringComparison.Ordinal);
        Assert.Contains("Strength: 1/2 (repair ", Tip(true, 1), StringComparison.Ordinal);
        Assert.DoesNotContain("Strength", Tip(false, 0), StringComparison.Ordinal);
    }

    /// <summary>The strength line holds the numbers, the mark and, for the viewer's damaged unit, the price.</summary>
    [Fact]
    public void TheStrengthLineStandsTheMarkBeforeThePrice()
    {
        (GameMap map, MatchState state, MatchUnit unit) = Snowy(true);
        MatchUnit enemy = state.Units.First(candidate => candidate.Owner == Owner.Of(new SeatId(2)) && candidate.Type == UnitType.Armor) with { Cell = unit.Cell, StepsLost = 2 };
        MatchState seen = state with
        {
            Units = [.. state.Units.Select(row => row.Id == enemy.Id ? enemy : row.Id == unit.Id ? row with { StepsLost = 1 } : row)],
            Settings = state.Settings with { FogOfWar = false },
        };
        var tips = new UnitBonusTips(map, OpeningMatch.ViewOf(map, seen, 1), UnitBirths.Of(map, seen, OpeningMatch.ViewOf(map, seen, 1), new Dictionary<UnitId, MatchUnit>(), new SeatId(1)));

        ImmutableArray<TipRun> own = StrengthRuns(tips.For(unit.Id)!);
        Assert.Equal(["Strength:", " ", "1/2", " ", string.Empty], own.Take(5).Select(run => run.Text));
        Assert.Equal(TipIcon.Blocked, own[4].Icon);
        Assert.StartsWith("(repair ", own[5].Text, StringComparison.Ordinal);

        ImmutableArray<TipRun> other = StrengthRuns(tips.For(enemy.Id)!);
        Assert.Equal(5, other.Length);
        Assert.Equal("1/3", other[2].Text);
        Assert.Equal(TipIcon.BlockedDouble, other[4].Icon);

        (GameMap whole, MatchState untouched, MatchUnit fresh) = Snowy(true);
        ImmutableArray<TipRun> full = StrengthRuns(new UnitBonusTips(whole, OpeningMatch.ViewOf(whole, untouched, 1)).For(fresh.Id)!);
        Assert.Equal(5, full.Length);
        Assert.Equal(TipIcon.Check, full[4].Icon);
    }

    /// <summary>The runs of a tip's strength line.</summary>
    /// <param name="tip">The tip.</param>
    private static ImmutableArray<TipRun> StrengthRuns(TipText tip) => Assert.Single(tip.Lines, line => line.Length > 0 && line[0].Text == "Strength:");

    /// <summary>The hex tip forecasts attrition, or says the city shelters.</summary>
    [Fact]
    public void TheHexTipForecastsAttrition()
    {
        (GameMap map, MatchState state, MatchUnit unit) = Snowy(true);

        Assert.Equal("Attrition: 25% for infantry and armor without a snow bonus", Attrition(map, state, unit.Cell));
        MatchState city = state with
        {
            Control = state.Control.SetItem(unit.Cell, unit.Owner),
            Infrastructure = state.Infrastructure.SetItem(unit.Cell, new HexInfrastructure(map.Profile.Rules.NavalMinUrbanCells, 0, 0)),
        };
        Assert.Equal("Attrition: none here (city shelter)", Attrition(map, city, unit.Cell));
        HexCell sea = map.Hexes.Keys.Order().First(cell => map.Hexes[cell].Terrain == TerrainKind.Water && WeatherRules.StateAt(map, cell, state.TurnNumber, state.Settings.Bonuses.StartMonth) != WeatherState.Mild);
        MatchState seen = state with { Settings = state.Settings with { FogOfWar = false } };
        Assert.Null(Attrition(map, seen, sea));
        (GameMap plainMap, MatchState off, MatchUnit same) = Snowy(false);
        Assert.Null(Attrition(plainMap, off, same.Cell));
    }

    /// <summary>A whole enemy armor unit is harder to destroy by ranged fire with step losses on.</summary>
    [Fact]
    public void TheRangedOddsCountHitsLeft()
    {
        int Kill(bool stepLosses)
        {
            GameMap map = _maps.Map("western_europe");
            MatchState state = OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai);
            MatchUnit shooter = state.Units.First(unit => unit.Owner == Owner.Of(new SeatId(1)) && unit.Type == UnitType.Armor);
            MatchUnit enemy = state.Units.First(unit => unit.Owner == Owner.Of(new SeatId(2)) && unit.Type == UnitType.Armor) with { Cell = shooter.Cell };
            state = state with
            {
                Units = [.. state.Units.Select(unit => unit.Id == enemy.Id ? enemy : unit)],
                Settings = state.Settings with { StepLosses = stepLosses },
            };
            MatchState planning = PlanningState.From(map, OpeningMatch.ViewOf(map, state, 1));
            var workspace = new ConsultWorkspace(map, planning, new SeatId(1));
            return BestOptionsOdds.Preview(workspace, [shooter.Id.ToString()], [enemy.Id.ToString()], shooter.Cell)!.KillPercent!.Value;
        }

        Assert.True(Kill(false) > 0);
        Assert.Equal(0, Kill(true));
    }
}
