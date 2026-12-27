using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Battles.Planning;

/// <summary>Tests what a gesture in a battle comes to.</summary>
/// <remarks>
/// <para>Purpose: Each branch of the reference's tactical double-click decisions, and that no draft set that the planner accepts is refused by the rules on an unchanged battle.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class BattleOrderPlannerTests(MapFixture maps)
{
    private (GameMap Map, MatchState State, BattlePlanning Planning) Open(bool port = false)
    {
        GameMap map = maps.Map("western_europe");
        MatchState state = PlanningBattles.Start(map, false, port);
        return (map, state, PlanningBattles.Rebuild(map, state));
    }

    private static ImmutableArray<UnitId> Standing(params SubUnit[] units) => [.. units.Select(unit => TacticalLossIds.Encode(unit.Id))];

    private static PlanRequest At(HexCell target, AimMode mode = AimMode.None, bool onCoin = false, params SubUnit[] units) =>
        new() { Selection = Standing(units), Target = target, Mode = mode, OnPiece = onCoin };

    private static HexCell OtherCell(BattlePlanning planning, SubUnit unit) =>
        planning.Context.Cells.First(cell => cell != unit.Cell && LegalDestinationsOf(planning, unit).Contains(cell));

    private static List<HexCell> LegalDestinationsOf(BattlePlanning planning, SubUnit unit) =>
        AgentWars.Core.Battles.Movement.LegalDestinations.For(planning.Battle, planning.Context.Terrain, planning.Context.Cells, unit, planning.Context.FactsOf(unit));

    /// <summary>An empty selection is ignored, and a hex outside the battle is refused unless aiming.</summary>
    [Fact]
    public void AnEmptySelectionIsIgnoredAndAnOutsideHexIsRefusedUnlessAiming()
    {
        (_, _, BattlePlanning planning) = Open();
        SubUnit unit = planning.Own.First(row => row.Type == UnitType.Infantry);
        HexCell outside = HexGrid.Disk(planning.Battle.Hex, 12).First(cell => !planning.Context.Cells.Contains(cell));

        Assert.Equal(PlanKind.Ignore, BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(unit.Cell)).Kind);
        BattlePlanResult refused = BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(outside, units: unit));
        Assert.Equal(PlanKind.Refused, refused.Kind);
        Assert.Equal(BattleOrderTexts.OutsideFootprint, refused.Refusal);
        Assert.Equal(PlanKind.Ignore, BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(outside, AimMode.Ranged, units: unit)).Kind);
    }

    /// <summary>Units that are already there are deselected, or ignored on a coin.</summary>
    [Fact]
    public void UnitsThatAreAlreadyThereAreDeselectedOrIgnoredOnACoin()
    {
        (_, _, BattlePlanning planning) = Open();
        SubUnit unit = planning.Own.First(row => row.Type == UnitType.Infantry);

        Assert.Equal(PlanKind.Deselect, BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(unit.Cell, units: unit)).Kind);
        Assert.Equal(PlanKind.Ignore, BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(unit.Cell, onCoin: true, units: unit)).Kind);
    }

    /// <summary>A march becomes a draft, and the drafts it makes are accepted by the rules of the battle.</summary>
    [Fact]
    public void AMarchBecomesADraftThatTheRulesAccept()
    {
        (GameMap map, MatchState state, BattlePlanning planning) = Open();
        SubUnit unit = planning.Own.First(row => row.Type == UnitType.Infantry);
        HexCell to = OtherCell(planning, unit);

        BattlePlanResult result = BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(to, units: unit));
        BattleReadyOrders ready = BattleOrderPlanner.ForReady(planning, result.Drafts!);

        Assert.Equal(PlanKind.March, result.Kind);
        Assert.True(result.ClearsSelection);
        Assert.Null(ready.Failure);
        BeatAttempt attempt = BattleBeat.Resolve(map, state, [(planning.Player.Seat!.Value, ready.Orders), (state.Battle!.Parties.Opposing.Seat!.Value, BeatOrders.None)], new AgentWars.Core.Randomness.SeededRandomSources());
        Assert.NotNull(attempt.Result);
    }

    /// <summary>A group where one unit cannot go is refused whole and changes nothing.</summary>
    [Fact]
    public void AGroupWhereOneUnitFailsChangesNothing()
    {
        (_, _, BattlePlanning planning) = Open(port: true);
        SubUnit infantry = planning.Own.First(row => row.Type == UnitType.Infantry);
        SubUnit ship = planning.Own.First(row => row.Type == UnitType.Naval);
        BattleDrafts start = BattleDrafts.Empty.With(new BeatMove(infantry.Id, OtherCell(planning, infantry)));
        PlanRequest Group(HexCell target) => At(target, units: [infantry, ship]);
        HexCell unreachable = planning.Context.Cells.First(cell => BattleOrderPlanner.Plan(planning, start, Group(cell)).Kind == PlanKind.Refused);

        BattlePlanResult result = BattleOrderPlanner.Plan(planning, start, Group(unreachable));

        Assert.Equal(PlanKind.Refused, result.Kind);
        Assert.Null(result.Drafts);
        Assert.StartsWith("No valid march path", result.Refusal, StringComparison.Ordinal);
    }

    private static int HexRange(HexCell from, HexCell to) => HexLines.Distance(from, to) ?? 0;

    /// <summary>Aimed fire at a target in range is a draft, and one out of range is refused with the core's text.</summary>
    [Fact]
    public void AimedFireInRangeIsADraftAndOutOfRangeIsRefused()
    {
        (_, _, BattlePlanning planning) = Open();
        SubUnit unit = planning.Own.First(row => row.Type == UnitType.Infantry);
        HexCell empty = planning.Context.Cells.First(cell => planning.Battle.SubUnits.All(other => other.Cell != cell));
        HexCell[] enemyCells = [.. planning.Battle.SubUnits.Where(other => other.Owner != planning.Player).Select(other => other.Cell).Distinct().OrderBy(cell => HexRange(unit.Cell, cell))];

        BattlePlanResult miss = BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(empty, AimMode.Ranged, units: unit));
        BattlePlanResult shot = BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(enemyCells[0], AimMode.Ranged, units: unit));
        BattlePlanResult far = BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(enemyCells[^1], AimMode.Ranged, units: unit));

        Assert.Equal(PlanKind.Refused, miss.Kind);
        Assert.False(string.IsNullOrEmpty(miss.Refusal));
        Assert.Equal(PlanKind.Drafts, shot.Kind);
        Assert.True(shot.EndsAim);
        Assert.Single(shot.Drafts!.Ranged);
        Assert.Equal(PlanKind.Refused, far.Kind);
        Assert.EndsWith("Target out of range.", far.Refusal, StringComparison.Ordinal);
    }

    /// <summary>Mixed air and ground, and a strike with ground units, are refused with the reference's words.</summary>
    [Fact]
    public void MixedAirAndAStrikeWithGroundUnitsAreRefusedWithTheReferencesWords()
    {
        (_, _, BattlePlanning planning) = Open(port: true);
        SubUnit air = planning.Own.First(row => row.Type == UnitType.Air);
        SubUnit infantry = planning.Own.First(row => row.Type == UnitType.Infantry);
        HexCell cell = planning.Context.Cells.First(c => c != air.Cell && c != infantry.Cell);

        Assert.Equal(BattleOrderTexts.MixedAir, BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(cell, units: [air, infantry])).Refusal);
        Assert.Equal(BattleOrderTexts.StrikeNeedsAir, BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(cell, AimMode.Strike, units: [air, infantry])).Refusal);
        Assert.Equal(BattleOrderTexts.MissileFire, BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(cell, AimMode.Launch, units: infantry)).Refusal);
    }

    /// <summary>A missile in a marching group is refused, and missiles alone are only deselected.</summary>
    [Fact]
    public void AMissileInAMarchIsRefusedAndMissilesAloneAreDeselected()
    {
        (GameMap map, MatchState state, BattlePlanning planning) = Open();
        SubUnit infantry = planning.Own.First(row => row.Type == UnitType.Infantry);
        SubUnit missile = infantry with { Id = new SubUnitId(new UnitId(infantry.Id.Parent.Side, UnitType.Missile, 999), 1), Type = UnitType.Missile };
        BattlePlanning armed = PlanningBattles.Rebuild(map, state with { Battle = state.Battle! with { SubUnits = [.. state.Battle!.SubUnits, missile] } });
        HexCell to = OtherCell(planning, infantry);

        Assert.Equal(BattleOrderTexts.MissileMarch, BattleOrderPlanner.Plan(armed, BattleDrafts.Empty, At(to, units: [infantry, missile])).Refusal);
        Assert.Equal(PlanKind.Deselect, BattleOrderPlanner.Plan(armed, BattleDrafts.Empty, At(to, units: missile)).Kind);
        Assert.Equal(BattleOrderTexts.MissileFire, BattleOrderPlanner.Plan(armed, BattleDrafts.Empty, At(to, AimMode.Ranged, units: missile)).Refusal);
    }

    /// <summary>A drop needs aircraft only, and a refused ferry says why on a unit's coin and deselects elsewhere.</summary>
    [Fact]
    public void ADropNeedsAircraftAndARefusedFerrySpeaksOnlyOnACoin()
    {
        (_, _, BattlePlanning planning) = Open(port: true);
        SubUnit air = planning.Own.First(row => row.Type == UnitType.Air);
        SubUnit infantry = planning.Own.First(row => row.Type == UnitType.Infantry);
        HexCell bare = planning.Context.Cells.First(cell => cell != air.Cell && !planning.Battle.Airports.Contains(cell));

        Assert.Equal(BattleOrderTexts.DropNeedsAir, BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(bare, AimMode.Drop, units: [air, infantry])).Refusal);
        Assert.Equal("Air drop needs infantry aboard.", BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(bare, AimMode.Drop, units: air)).Refusal);
        Assert.False(string.IsNullOrEmpty(BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(bare, onCoin: true, units: air)).Refusal));
        Assert.Equal(PlanKind.Deselect, BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(bare, units: air)).Kind);
    }

    /// <summary>A march that needs more beats stays as an order for the rest of its way.</summary>
    [Fact]
    public void ALongMarchStaysAnOrderForTheBeatsItNeeds()
    {
        (_, _, BattlePlanning planning) = Open();
        SubUnit unit = planning.Own.First(row => row.Type == UnitType.Infantry);
        HexCell far = planning.Context.Cells.OrderByDescending(cell => HexRange(unit.Cell, cell)).First();
        BattleDrafts drafts = BattleDrafts.Empty.With(new BeatMove(unit.Id, far));

        BattleReadyOrders ready = BattleOrderPlanner.ForReady(planning, drafts);

        Assert.Null(ready.Failure);
        Assert.Single(ready.Continuations);
        BattleDrafts next = BattleDrafts.AfterBeat(ready.Continuations);
        Assert.Equal(far, Assert.Single(next.Moves).To);
        Assert.NotEqual(far, Assert.Single(ready.Orders.Moves).To);
    }
}
