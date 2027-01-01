using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Battles.Planning;

/// <summary>Tests the tooltips of a hex in a battle and of the order a double-click would give.</summary>
/// <remarks>
/// <para>Purpose: Hovering must tell what the reference tells, and the odds of a shot must be the ones an AI commander reads for the same shot.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattleTooltipTests(MapFixture maps)
{
    private static string TextOf(TipText tip) => string.Join("\n", tip.Lines.Select(line => string.Concat(line.Select(run => run.Text))));

    private static ImmutableArray<UnitId> Standing(params SubUnit[] units) => [.. units.Select(unit => TacticalLossIds.Encode(unit.Id))];

    private BattlePlanning Open(bool port = false) => PlanningBattles.Rebuild(maps.Map("western_europe"), PlanningBattles.Start(maps.Map("western_europe"), false, port));

    /// <summary>A hex tip has the code, Terrain and no Control, Production or Tech, a lone token adds its bonuses, and the token's own tip holds only its lines.</summary>
    [Fact]
    public void AHexTipHasItsCodeAndTerrainAndALoneTokenAddsBonuses()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, false);
        HexCell empty = PlanningBattles.Rebuild(map, state).Context.Cells.First(cell => state.Battle!.SubUnits.All(other => other.Cell != cell));
        SubUnit lone = state.Battle!.SubUnits.First(row => row.Owner == Owner.Of(PlanningBattles.One) && row.Type == UnitType.Infantry);
        Battle spread = state.Battle with { SubUnits = [.. state.Battle!.SubUnits.Select(row => row.Id == lone.Id ? row with { Cell = empty } : row)] };
        BattlePlanning planning = PlanningBattles.Rebuild(map, state with { Battle = spread });
        HexCell bare = planning.Context.Cells.First(cell => planning.Battle.SubUnits.All(other => other.Cell != cell));

        string plain = TextOf(BattleHexTooltip.Build(planning, bare)!);
        string token = TextOf(BattleHexTooltip.Build(planning, empty,
            _ => (new UnitIdentity("Test Unit", "Year 1", null), new BirthFacts(null, null, null, [], null)))!);

        Assert.StartsWith($"({HexCodes.For(map)[planning.Battle.Hex]}.{planning.Context.Area.TryCode(bare)})", plain, StringComparison.Ordinal);
        Assert.Contains("Terrain:", plain, StringComparison.Ordinal);
        Assert.DoesNotContain("Control", plain, StringComparison.Ordinal);
        Assert.DoesNotContain("Production", plain, StringComparison.Ordinal);
        Assert.DoesNotContain("Tech", plain, StringComparison.Ordinal);
        Assert.Contains("Unit: Test Unit", token, StringComparison.Ordinal);
        Assert.Contains("Bonuses:", token, StringComparison.Ordinal);
        Assert.Null(BattleHexTooltip.Build(planning, HexGrid.Disk(planning.Battle.Hex, 12).First(cell => !planning.Context.Area.Contains(cell))));

        string own = TextOf(BattleHexTooltip.UnitTip(planning, empty, _ => (new UnitIdentity("Test Unit", "Year 1", null), new BirthFacts(null, null, null, [], null)))!);
        Assert.StartsWith("Unit: Test Unit", own, StringComparison.Ordinal);
        Assert.DoesNotContain("Terrain:", own, StringComparison.Ordinal);
        Assert.Null(BattleHexTooltip.UnitTip(planning, bare, _ => (new UnitIdentity("Test Unit", "Year 1", null), new BirthFacts(null, null, null, [], null))));
        Assert.True(BattleHexTooltip.HasUnitTip(planning, empty, _ => (new UnitIdentity("Test Unit", "Year 1", null), new BirthFacts(null, null, null, [], null))));
        Assert.False(BattleHexTooltip.HasUnitTip(planning, bare, _ => (new UnitIdentity("Test Unit", "Year 1", null), new BirthFacts(null, null, null, [], null))));
        Assert.False(BattleHexTooltip.HasUnitTip(planning, empty, null));
    }

    /// <summary>A lone sub-unit's tip shows its own hits left with step losses on, and no Strength line with them off.</summary>
    [Fact]
    public void ALoneSubUnitsTipShowsItsOwnStrength()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, false);
        SubUnit lone = state.Battle!.SubUnits.First(row => row.Owner == Owner.Of(PlanningBattles.One) && row.Type == UnitType.Armor);
        HexCell empty = PlanningBattles.Rebuild(map, state).Context.Cells.First(cell => state.Battle.SubUnits.All(other => other.Cell != cell));
        Battle spread = state.Battle with { SubUnits = [.. state.Battle.SubUnits.Select(row => row.Id == lone.Id ? row with { Cell = empty, StepsLost = 1 } : row)] };
        (UnitIdentity?, BirthFacts?) Identify(SubUnit unit) => (new UnitIdentity("Test Unit", "Year 1", null), new BirthFacts(null, null, null, [], null));

        string Tip(bool stepLosses) => TextOf(BattleHexTooltip.UnitTip(
            PlanningBattles.Rebuild(map, state with { Battle = spread, Settings = state.Settings with { StepLosses = stepLosses } }),
            empty,
            Identify)!);

        Assert.Contains("2/3", Tip(true), StringComparison.Ordinal);
        Assert.DoesNotContain("2/3", Tip(false), StringComparison.Ordinal);
        Assert.DoesNotContain("repair", Tip(true), StringComparison.Ordinal);
    }

    /// <summary>The first line holds the cell's code, then its place name with the country's flag.</summary>
    [Fact]
    public void TheFirstLineNamesThePlaceOfTheCell()
    {
        BattlePlanning planning = Open();
        HexCell named = planning.Context.Cells.First(cell => planning.Context.Map.TacticalPlaces.Of(cell) is { CaptionText.Length: > 0 });
        HexPlace place = planning.Context.Map.TacticalPlaces.Of(named)!;

        ImmutableArray<TipRun> first = BattleHexTooltip.Build(planning, named)!.Lines[0];

        Assert.True(first[0].Style == TipRunStyle.Bold);
        Assert.Equal(place.CaptionText, string.Concat(first.Skip(2).Select(run => run.Text)));
        Assert.Contains(first, run => run.FlagCode is not null);
    }

    /// <summary>Urban, Rubble and a fortification belong to the Terrain line, and Features names Airport, Seaport, Road and Rail, as the reference does.</summary>
    [Fact]
    public void FeaturesNameRoadsAndTheTerrainLineHoldsTheUrbanVariants()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, false);
        AgentWars.Core.Views.BattleView view = BattleViews.For(map, state, PlanningBattles.One)!.View!;
        ImmutableArray<UnitBirth> births = [];
        BattleCellView first = view.Cells[0];
        BattleCellView second = view.Cells[1];
        ImmutableArray<bool> sides = [true, false, false, false, false, false];
        AgentWars.Core.Views.BattleView changed = view with
        {
            Cells =
            [
                first with { Urban = true, Airport = true, Road = sides },
                second with { Rubble = true, Urban = true, Seaport = true },
                .. view.Cells.Skip(2),
            ],
        };
        BattlePlanning planning = BattlePlanning.From(map, MatchViewProjection.For(map, state, PlanningBattles.One), changed, births, PlanningBattles.One);

        string urban = TextOf(BattleHexTooltip.Build(planning, first.Cell)!);
        string rubble = TextOf(BattleHexTooltip.Build(planning, second.Cell)!);

        Assert.Contains("Features: Airport, Road", urban, StringComparison.Ordinal);
        Assert.Contains("Effects: All Range, All Movement, Ground & Naval Cover", urban, StringComparison.Ordinal);
        Assert.Matches(@"Terrain: \w+, Urban", urban);
        Assert.Contains("Features: Seaport", rubble, StringComparison.Ordinal);
        Assert.Matches(@"Terrain: \w+, Rubble", rubble);
        Assert.DoesNotContain("Urban", rubble, StringComparison.Ordinal);
        Assert.Contains("Effects: All Movement, All Range, Ground & Naval Cover", rubble, StringComparison.Ordinal);
    }

    /// <summary>A shot in range shows the enemy roster and the odds an AI commander reads, and one out of range is blocked.</summary>
    [Fact]
    public void AShotShowsTheRosterAndTheSameOddsAnAiReads()
    {
        BattlePlanning planning = Open();
        SubUnit unit = planning.Own.First(row => row.Type == UnitType.Infantry);
        HexCell[] enemyCells = [.. planning.Battle.SubUnits.Where(other => other.Owner != planning.Player).Select(other => other.Cell).Distinct().OrderBy(cell => HexLines.Distance(unit.Cell, cell) ?? 0)];
        PlanRequest Shot(HexCell target) => new() { Selection = Standing(unit), Target = target, Mode = AimMode.Ranged };

        OrderTip near = BattleOrderTips.Build(planning, BattleDrafts.Empty, Shot(enemyCells[0]), _ => "Foe")!;
        OrderTip far = BattleOrderTips.Build(planning, BattleDrafts.Empty, Shot(enemyCells[^1]), _ => "Foe")!;
        string expected = new BattleOdds(new AgentWars.Core.Battles.Tools.BattleView(planning.Context, PlanningBattles.One)).Resolve("ranged", [unit.Id.ToString()], enemyCells[0]);

        Assert.False(near.Transient);
        Assert.Contains("Foe:", TextOf(near.Text), StringComparison.Ordinal);
        Assert.Contains(expected, TextOf(near.Text), StringComparison.Ordinal);
        Assert.True(far.Transient);
        Assert.StartsWith("Blocked:", TextOf(far.Text), StringComparison.Ordinal);
        Assert.Contains("Range", TextOf(far.Text), StringComparison.Ordinal);
    }

    /// <summary>Each row of a cell that holds several sub-units shows its parent, then its own sub-unit's name and hits left.</summary>
    /// <param name="stepLosses">Whether step losses are on.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SubUnitsThatShareACellEachHaveTheirOwnTip(bool stepLosses)
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, false);
        SubUnit[] armor = [.. state.Battle!.SubUnits.Where(row => row.Owner == Owner.Of(PlanningBattles.One) && row.Type == UnitType.Armor).Take(3)];
        Assert.Equal(3, armor.Length);
        Battle stacked = state.Battle with
        {
            SubUnits = [.. state.Battle.SubUnits.Select(row => Array.FindIndex(armor, unit => unit.Id == row.Id) is var lost and >= 0 ? row with { Cell = armor[0].Cell, StepsLost = lost } : row)],
        };
        BattlePlanning planning = PlanningBattles.Rebuild(map, state with { Battle = stacked, Settings = state.Settings with { StepLosses = stepLosses } });
        (UnitIdentity?, BirthFacts?) Identify(SubUnit unit) => (new UnitIdentity("Test Unit", "Year 1", null), new BirthFacts(null, null, null, [], null));

        string[] tips = [.. armor.Select(unit => TextOf(BattleHexTooltip.SubUnitTip(planning, TacticalLossIds.Encode(unit.Id), Identify)!))];

        Assert.Null(BattleHexTooltip.UnitTip(planning, armor[0].Cell, Identify));
        Assert.All(tips, tip => Assert.Contains("Unit: Test Unit", tip, StringComparison.Ordinal));
        string[] numbers = ["3/3", "2/3", "1/3"];
        for (int index = 0; index < tips.Length; index++)
        {
            string named = $"Sub-unit: {BattleNames.Of(TacticalLossIds.Encode(armor[index].Id))}";
            Assert.Contains(named, tips[index], StringComparison.Ordinal);
            Assert.Equal(stepLosses, tips[index].Contains($"{named}\nStrength: {numbers[index]}", StringComparison.Ordinal));
            Assert.Equal(stepLosses, tips[index].Contains("Strength:", StringComparison.Ordinal));
        }
    }

    /// <summary>A missile's tip names its sub-unit and has no Strength line, and the world map's facts have neither line.</summary>
    [Fact]
    public void AMissilesTipNamesItAndHasNoStrengthLine()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, false);
        SubUnit chosen = state.Battle!.SubUnits.First(row => row.Owner == Owner.Of(PlanningBattles.One));
        Battle armed = state.Battle with { SubUnits = [.. state.Battle.SubUnits.Select(row => row.Id == chosen.Id ? row with { Type = UnitType.Missile } : row)] };
        BattlePlanning planning = PlanningBattles.Rebuild(map, state with { Battle = armed, Settings = state.Settings with { StepLosses = true } });
        var identity = new UnitIdentity("Test Unit", "Year 1", null);
        var birth = new BirthFacts(null, null, null, [], null);

        string tip = TextOf(BattleHexTooltip.SubUnitTip(planning, TacticalLossIds.Encode(chosen.Id), _ => (identity, birth))!);
        string world = TextOf(BonusesTip.Describe(birth, state.Settings.Bonuses, identity)!);

        Assert.Contains($"Sub-unit: {BattleLabels.Of(chosen.Id)}", tip, StringComparison.Ordinal);
        Assert.DoesNotContain("Strength:", tip, StringComparison.Ordinal);
        Assert.DoesNotContain("Sub-unit:", world, StringComparison.Ordinal);
    }

    /// <summary>Two tips joined keep every line of both, with a gap between them.</summary>
    [Fact]
    public void AJoinedTipKeepsBothParts()
    {
        var hint = TipText.Plain("Blocked: Range");
        var unit = TipText.Plain("Unit: Test Unit");

        TipText joined = BattleHexTooltip.Followed(hint, unit);

        Assert.Equal("Blocked: Range\n\nUnit: Test Unit", TextOf(joined));
    }

    /// <summary>An ID that names no sub-unit of the battle, and a unit with no known birth, have no tip.</summary>
    [Fact]
    public void ARowOfAnUnknownUnitHasNoTip()
    {
        BattlePlanning planning = Open();
        SubUnit unit = planning.Battle.SubUnits[0];
        (UnitIdentity?, BirthFacts?) Identify(SubUnit row) => (new UnitIdentity("Test Unit", "Year 1", null), new BirthFacts(null, null, null, [], null));

        Assert.NotNull(BattleHexTooltip.SubUnitTip(planning, TacticalLossIds.Encode(unit.Id), Identify));
        Assert.Null(BattleHexTooltip.SubUnitTip(planning, TacticalLossIds.Encode(unit.Id), _ => (null, null)));
        Assert.Null(BattleHexTooltip.SubUnitTip(planning, TacticalLossIds.Encode(unit.Id with { Slot = 999 }), Identify));
        Assert.Null(BattleHexTooltip.SubUnitTip(planning, unit.Parent, Identify));
    }

    /// <summary>With step losses the kill chance of a shot uses the hits the target has left.</summary>
    [Fact]
    public void AShotsKillChanceUsesTheTargetsHitsLeft()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, false);
        state = state with { Settings = state.Settings with { StepLosses = true } };
        BattlePlanning opened = PlanningBattles.Rebuild(map, state);
        SubUnit unit = opened.Own.First(row => row.Type == UnitType.Infantry);
        HexCell target = opened.Battle.SubUnits.Where(other => other.Owner != opened.Player && other.Type != UnitType.Missile).Select(other => other.Cell).Distinct().OrderBy(cell => HexLines.Distance(unit.Cell, cell) ?? 0).First();
        SubUnit lone = state.Battle!.SubUnits.First(row => row.Cell == target && row.Owner != opened.Player);
        state = state with { Battle = state.Battle with { SubUnits = [.. state.Battle.SubUnits.Where(row => row.Cell != target || row.Id == lone.Id)] } };
        Battle worn = state.Battle! with
        {
            SubUnits = [.. state.Battle.SubUnits.Select(row => row.Id == lone.Id ? row with { StepsLost = UnitStrength.MaxHits(state.Settings, row.Type) - 1 } : row)],
        };

        string Tip(MatchState from) => TextOf(BattleOrderTips.Build(PlanningBattles.Rebuild(map, from), BattleDrafts.Empty, new PlanRequest { Selection = Standing(unit), Target = target, Mode = AimMode.Ranged }, _ => "Foe")!.Text);

        Assert.Contains("Kill: 0%", Tip(state), StringComparison.Ordinal);
        Assert.DoesNotContain("Kill: 0%", Tip(state with { Battle = worn }), StringComparison.Ordinal);
    }

    /// <summary>No selection gives no tip, and every refused drop reads "Cannot strike here".</summary>
    [Fact]
    public void ARefusedDropIsCannotStrikeHereAndNoSelectionGivesNothing()
    {
        BattlePlanning planning = Open(port: true);
        SubUnit air = planning.Own.First(row => row.Type == UnitType.Air);
        HexCell cell = planning.Context.Cells.First(candidate => candidate != air.Cell);

        OrderTip drop = BattleOrderTips.Build(planning, BattleDrafts.Empty, new PlanRequest { Selection = Standing(air), Target = cell, Mode = AimMode.Drop }, _ => "Foe")!;
        OrderTip? none = BattleOrderTips.Build(planning, BattleDrafts.Empty, new PlanRequest { Selection = [], Target = cell }, _ => "Foe");

        Assert.Contains(BattleOrderTips.CannotStrikeHere, TextOf(drop.Text), StringComparison.Ordinal);
        Assert.True(drop.Transient);
        Assert.Null(none);
    }
}
