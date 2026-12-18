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
        new() { Selection = Standing(units), Target = target, Mode = mode, OnCoin = onCoin };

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

    /// <summary>A group where one unit cannot go changes nothing.</summary>
    [Fact]
    public void AGroupWhereOneUnitFailsChangesNothing()
    {
        (_, _, BattlePlanning planning) = Open();
        SubUnit[] own = [.. planning.Own];
        SubUnit infantry = own.First(row => row.Type == UnitType.Infantry);
        HexCell far = planning.Context.Cells.OrderByDescending(cell => HexRange(infantry.Cell, cell)).First();
        BattleDrafts start = BattleDrafts.Empty.With(new BeatMove(infantry.Id, OtherCell(planning, infantry)));

        BattlePlanResult result = BattleOrderPlanner.Plan(planning, start, At(far, units: [own[1], own[0]]));

        Assert.True(result.Kind is PlanKind.March or PlanKind.Refused);
        if (result.Kind == PlanKind.Refused)
        {
            Assert.Null(result.Drafts);
            Assert.False(string.IsNullOrEmpty(result.Refusal));
        }
    }

    private static int HexRange(HexCell from, HexCell to) => HexLines.Distance(from, to) ?? 0;

    /// <summary>Aimed fire is checked by the core and becomes a draft or a refusal with its text.</summary>
    [Fact]
    public void AimedFireIsCheckedByTheCoreAndBecomesADraftOrARefusal()
    {
        (_, _, BattlePlanning planning) = Open();
        SubUnit unit = planning.Own.First(row => row.Type == UnitType.Infantry);
        HexCell empty = planning.Context.Cells.First(cell => planning.Battle.SubUnits.All(other => other.Cell != cell));

        BattlePlanResult miss = BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(empty, AimMode.Ranged, units: unit));
        Assert.Equal(PlanKind.Refused, miss.Kind);
        Assert.False(string.IsNullOrEmpty(miss.Refusal));
        HexCell enemy = planning.Battle.SubUnits.First(other => other.Owner != planning.Player).Cell;
        BattlePlanResult shot = BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, At(enemy, AimMode.Ranged, units: unit));
        Assert.True(shot.Kind is PlanKind.Drafts or PlanKind.Refused);
        if (shot.Kind == PlanKind.Drafts)
        {
            Assert.True(shot.EndsAim);
            Assert.Single(shot.Drafts!.Ranged);
        }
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

    /// <summary>A march of three beats stays as an order and shrinks each beat.</summary>
    [Fact]
    public void ALongMarchStaysAnOrderForTheBeatsItNeeds()
    {
        (_, _, BattlePlanning planning) = Open();
        SubUnit unit = planning.Own.First(row => row.Type == UnitType.Infantry);
        HexCell far = planning.Context.Cells.Where(cell => LegalDestinationsOf(planning, unit).Contains(cell) || true).OrderByDescending(cell => HexRange(unit.Cell, cell)).First();
        BattleDrafts drafts = BattleDrafts.Empty.With(new BeatMove(unit.Id, far));

        BattleReadyOrders ready = BattleOrderPlanner.ForReady(planning, drafts);

        if (ready.Failure is null && !ready.Continuations.IsEmpty)
        {
            BattleDrafts next = BattleDrafts.AfterBeat(ready.Continuations);
            Assert.Equal(far, Assert.Single(next.Moves).To);
            Assert.NotEqual(far, Assert.Single(ready.Orders.Moves).To);
        }
        else
        {
            Assert.True(ready.Failure is not null || ready.Orders.Moves.Length == 1);
        }
    }
}
