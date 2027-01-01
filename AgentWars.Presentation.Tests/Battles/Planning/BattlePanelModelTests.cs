using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Selection;
using AgentWars.Presentation.Tests.Support;
using AgentWars.Presentation.Tests.Surface;
using AgentWars.Presentation.Tooltips;
using System.Collections.Immutable;

namespace AgentWars.Presentation.Tests.Battles.Planning;

/// <summary>Tests the models behind a battle's panel, callout, cargo tab and Ready button.</summary>
/// <remarks>
/// <para>Purpose: A battle's controls read from the battle as the rules see it, so each model must name hexes with the battle's codes, give the battle's aim buttons and leave the world map's models unchanged.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattlePanelModelTests(MapFixture maps)
{
    private (MatchState State, BattlePlanning Planning, BattleUnitBoard Board) Open(bool port)
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, port);
        BattlePlanning planning = PlanningBattles.Rebuild(map, state);
        return (state, planning, BattleUnitBoard.Create(planning.View, PlanningBattles.One, new HashSet<SeatId>()));
    }

    private static BattleSelectionInput InputFor(BattlePlanning planning, BattleUnitBoard board, BattleDrafts drafts, params SubUnit[] units) =>
        new() { Planning = planning, Board = board, Drafts = drafts, Selection = UnitSelection.Of(units.Select(unit => TacticalLossIds.Encode(unit.Id))) };

    /// <summary>The panel names the hex with the battle's code, says "No orders" and shows the order of a draft.</summary>
    [Fact]
    public void ThePanelUsesTheBattlesCodesAndShowsOrders()
    {
        (_, BattlePlanning planning, BattleUnitBoard board) = Open(false);
        SubUnit unit = planning.Own.First(row => row.Type == UnitType.Infantry);
        HexCell to = planning.Context.Cells.First(cell => cell != unit.Cell);

        SelectionPanelModel plain = SelectionPanelModel.ForBattle(InputFor(planning, board, BattleDrafts.Empty, unit))!;
        SelectionPanelModel ordered = SelectionPanelModel.ForBattle(InputFor(planning, board, BattleDrafts.Empty.With(new BeatMove(unit.Id, to)), unit))!;

        Assert.Equal(planning.Context.Area.TryCode(unit.Cell), plain.HexCode);
        Assert.False(plain.Rows[0].HasOrder);
        Assert.Equal("No orders", plain.Rows[0].OrderText);
        Assert.Contains("→ " + planning.Context.Area.TryCode(to), ordered.Rows[0].OrderText, StringComparison.Ordinal);
        Assert.True(plain.Support is { IsVisible: true, IsEnabled: true, Kind: AimMode.Ranged });
        Assert.All(plain.Rows, row => Assert.Equal(DismissStep.None, row.Dismiss));
        Assert.Single(plain.Chips);
        Assert.Null(SelectionPanelModel.ForBattle(InputFor(planning, board, BattleDrafts.Empty)));
    }

    /// <summary>A battle's aim buttons let infantry fire and never let a missile aim.</summary>
    [Fact]
    public void InfantryMayFireAndMissilesMayNot()
    {
        Assert.True(AimButton.InBattle([UnitType.Infantry]) is { IsEnabled: true, Kind: AimMode.Ranged });
        Assert.True(AimButton.InBattle([UnitType.Air, UnitType.Air]) is { IsEnabled: true, Kind: AimMode.Strike });
        AimButton missile = AimButton.InBattle([UnitType.Missile]);
        Assert.False(missile.IsEnabled);
        Assert.Equal(AimButton.MissilesCannotFireInBattle, missile.Reason);
        Assert.Equal(AimButton.StrikeNeedsAirOnly, AimButton.InBattle([UnitType.Air, UnitType.Infantry]).Reason);
        Assert.False(AimButton.InBattle([]).IsVisible);
    }

    /// <summary>The callout names sides through the function it is given.</summary>
    [Fact]
    public void TheCalloutNamesSidesThroughAFunction()
    {
        (_, BattlePlanning planning, BattleUnitBoard board) = Open(false);
        UnitPile pile = board.Piles.First(candidate => candidate.Units.Any(unit => unit.Owner != planning.Player));

        StackCalloutModel model = StackCalloutModel.Create(owner => "Foe", true, pile, UnitSelection.Empty, PlanningBattles.One, PlainSettings.Off);

        Assert.All(model.Rows.Where(row => row.Unit.Owner != planning.Player), row => Assert.StartsWith("Foe · ", row.Text, StringComparison.Ordinal));
        Assert.DoesNotContain("-i", string.Concat(model.Rows.Select(row => row.Text)), StringComparison.Ordinal);
    }

    /// <summary>With step losses a sub-unit's row has its damage mark and no weather mark, and a missile's row has neither.</summary>
    [Fact]
    public void TheCalloutMarksADamagedSubUnit()
    {
        AgentWars.Core.Geometry.HexCell cell = BattleSamples.Cells[0];
        BattleView view = BattleSamples.View(
            1,
            BattleSamples.Row(BattleSamples.Sub(1, UnitType.Armor, 1, 1), cell) with { StepsLost = 1 },
            BattleSamples.Row(BattleSamples.Sub(1, UnitType.Armor, 1, 2), cell),
            BattleSamples.Row(BattleSamples.Sub(1, UnitType.Missile, 1, 1), cell));
        UnitPile pile = BattleUnitBoard.Create(view, PlanningBattles.One, new HashSet<SeatId>()).PileAt(cell)!;
        pile = pile with { Units = [.. pile.Units.Select((unit, index) => unit with { StepsLost = unit.Type == UnitType.Armor && unit.Id == TacticalLossIds.Encode(BattleSamples.Sub(1, UnitType.Armor, 1, 1)) ? 1 : 0 })] };

        StackCalloutModel model = StackCalloutModel.Create(owner => "Foe", false, pile, UnitSelection.Empty, PlanningBattles.One, PlainSettings.On);

        Assert.Equal(TipIcon.YellowCross, model.Rows.Single(row => row.Unit.StepsLost == 1).DamageMark);
        Assert.Equal(TipIcon.Check, model.Rows.Single(row => row.Unit.Type == UnitType.Armor && row.Unit.StepsLost == 0).DamageMark);
        Assert.Equal(TipIcon.None, model.Rows.Single(row => row.Unit.Type == UnitType.Missile).DamageMark);
        Assert.All(model.Rows, row => Assert.Null(row.WeatherMark));
    }

    /// <summary>A ship's stack offers loading, and the unit it carries is named without a stand-in ID.</summary>
    [Fact]
    public void AShipOffersLoading()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, true);
        SubUnit ship = state.Battle!.SubUnits.First(unit => unit.Type == UnitType.Naval && unit.Owner == Owner.Of(PlanningBattles.One));
        SubUnit land = state.Battle.SubUnits.First(unit => unit.Type == UnitType.Infantry && unit.Owner == ship.Owner);
        Battle stacked = state.Battle with { SubUnits = [.. state.Battle.SubUnits.Select(unit => unit.Id == land.Id ? unit with { Cell = ship.Cell } : unit)] };
        BattlePlanning planning = PlanningBattles.Rebuild(map, state with { Battle = stacked });

        TransportTabModel model = TransportTabModel.ForBattle(planning, ship.Cell)!;

        TransportRow row = Assert.Single(model.Rows);
        Assert.False(row.IsAir);
        Assert.All(row.Slots, slot => Assert.False(slot.DebarkEnabled));
        Assert.Contains(TacticalLossIds.Encode(land.Id), row.Slots[0].Options);
        Assert.Null(TransportTabModel.ForBattle(planning, planning.Own.First(unit => unit.Type == UnitType.Armor).Cell));
    }

    /// <summary>A player who watches a battle gets rows with no toggle and no Transport tab, also on a cell with a ship and a unit to load.</summary>
    [Fact]
    public void AWatchersPopupGivesNoOrderControl()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, true);
        SubUnit ship = state.Battle!.SubUnits.First(unit => unit.Type == UnitType.Naval && unit.Owner == Owner.Of(PlanningBattles.One));
        SubUnit land = state.Battle.SubUnits.First(unit => unit.Type == UnitType.Infantry && unit.Owner == ship.Owner);
        Battle stacked = state.Battle with { SubUnits = [.. state.Battle.SubUnits.Select(unit => unit.Id == land.Id ? unit with { Cell = ship.Cell } : unit)] };
        MatchState fought = state with { Battle = stacked };
        var watcher = new SeatId(3);
        BattleView view = BattleViews.For(map, fought, PlanningBattles.One)!.View!;
        BattlePlanning planning = BattlePlanning.From(map, MatchViewProjection.For(map, fought, PlanningBattles.One), view, [], watcher);
        UnitPile pile = BattleUnitBoard.Create(view, watcher, new HashSet<SeatId>()).PileAt(ship.Cell)!;

        StackCalloutModel model = StackCalloutModel.Create(owner => "Side", false, pile, UnitSelection.Empty, watcher, fought.Settings);

        Assert.NotEmpty(model.Rows);
        Assert.All(model.Rows, row => Assert.False(row.HasToggle));
        Assert.False(model.HasAll);
        Assert.Null(TransportTabModel.ForBattle(planning, ship.Cell));
    }

    /// <summary>A loaded ship offers its landing button where the battle's hex allows unloading, and not where it does not, and the press passes the client's own check only where it shows.</summary>
    [Fact]
    public void ALoadedShipOffersLandingOnlyWhereItsHexAllowsIt()
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, true);
        SubUnit ship = state.Battle!.SubUnits.First(unit => unit.Type == UnitType.Naval && unit.Owner == Owner.Of(PlanningBattles.One));
        SubUnit land = state.Battle.SubUnits.First(unit => unit.Type == UnitType.Infantry && unit.Owner == ship.Owner);
        Battle loaded = state.Battle with { SubUnits = [.. state.Battle.SubUnits.Select(unit => unit.Id == land.Id ? unit with { Cell = ship.Cell, EmbarkedOn = ship.Id } : unit)] };
        BattlePlanning atPort = PlanningBattles.Rebuild(map, state with { Battle = loaded });
        HexCell hex = loaded.Hex;
        GameMap inland = map with { Hexes = map.Hexes.SetItem(hex, map.Hexes[hex] with { Terrain = TerrainKind.Plains }) };
        MatchState bare = state with { Battle = loaded, Infrastructure = state.Infrastructure.SetItem(hex, default) };

        TransportRow port = Assert.Single(TransportTabModel.ForBattle(atPort, ship.Cell)!.Rows);
        TransportRow dry = Assert.Single(TransportTabModel.ForBattle(PlanningBattles.Rebuild(inland, bare), ship.Cell)!.Rows);

        Assert.True(TransportHexes.CanUnload(map, atPort.Context.State, atPort.Player, hex));
        Assert.True(port.Slots[0].DebarkEnabled);
        Assert.False(dry.Slots[0].DebarkEnabled);
        Assert.Null(BattleCargo.Check(atPort, ship.Cell, ship.Id, 1, null).Refusal);
        Assert.Equal(SlotEdits.DebarkNotAvailable, BattleCargo.Check(PlanningBattles.Rebuild(inland, bare), ship.Cell, ship.Id, 1, null).Refusal);
    }

    /// <summary>A party that pressed Ready waits with no wait text, and an observer shows the commanders' wait.</summary>
    [Fact]
    public void APartyWaitsAfterItsPressAndAnObserverShowsTheWait()
    {
        var party = new BattleReadyInput(BattleStage.Planning, 0, true, 3) { IsParty = true };
        var observer = new BattleReadyInput(BattleStage.Planning, 0, true, 3);
        var idle = new BattleReadyInput(BattleStage.Planning, 0, false, 0) { IsParty = true };
        var opponentPlans = new BattleReadyInput(BattleStage.Planning, 1, false, 4) { IsParty = true };

        Assert.False(BattleReady.Of(party).IsEnabled);
        Assert.Equal(ReadyMode.Playback, BattleReady.Of(party).Mode);
        Assert.Equal(ReadyMode.AiThinking, BattleReady.Of(observer).Mode);
        Assert.True(BattleReady.Of(idle).IsEnabled);
        Assert.False(BattleReady.Of(opponentPlans).IsEnabled);
        Assert.Equal(ReadyMode.AiThinking, BattleReady.Of(opponentPlans).Mode);
    }

    /// <summary>The checkbox never presses for a party.</summary>
    [Fact]
    public void TheCheckboxNeverPressesForAParty()
    {
        ReadyState ready = BattleReady.Of(new BattleReadyInput(BattleStage.Planning, 0, false, 0));

        Assert.True(BattleAutoAdvance.ShouldPress(ready, true, false, false, ("b", 1), null));
        Assert.False(BattleAutoAdvance.ShouldPress(ready, true, false, true, ("b", 1), null));
    }

    /// <summary>A party's header has no countdown and no holding-fire note, and its own Exit tip.</summary>
    [Fact]
    public void APartysHeaderHasNoCountdownAndItsOwnExitTip()
    {
        BattleHeaderInput input = new BattleHeaderInput { Code = null, Caption = "Paris", Beat = 2, BeatLimit = 30, AiOnly = true, Playing = false, QuietStreak = 2, Ended = false, DateText = "April", GarrisonDefends = false, WeatherWord = null, WeatherIcon = null, Lead = BattleSamples.Lead, Opposing = BattleSamples.Opposing, LeadName = "Gaul", OpposingName = "Rome", LeadCount = 3, OpposingCount = 1 };

        BattleHeaderModel watcher = BattleHeaderModel.Create(input);
        BattleHeaderModel party = BattleHeaderModel.Create(input with { IsParty = true });

        Assert.NotNull(watcher.BeatsLeft);
        Assert.Null(party.BeatsLeft);
        Assert.DoesNotContain("Holding fire", party.Status, StringComparison.Ordinal);
        Assert.Contains("Holding fire", watcher.Status, StringComparison.Ordinal);
        Assert.Equal(AgentWars.Presentation.Tooltips.BattleControlTips.HumanExit, party.ExitTip);
        Assert.NotEqual(party.ExitTip, watcher.ExitTip);
    }
}
