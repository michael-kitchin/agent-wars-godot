using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Battles.Fire;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Air;

/// <summary>Tests the air drops of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the six cases of the reference's <c>tacticalAirDrop.test.ts</c> and adds the group check and the ferry filter. A die that always misses is a draw near 1, and one that always hits is a draw of 0.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleAirDropsTests
{
    /// <summary>The id of the air sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: Names the air unit in every case.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: One fixed id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SubUnitId AirId = BattleWorld.Id(UnitType.Air, 1);

    /// <summary>The id of the first infantry sub-unit aboard.</summary>
    /// <remarks>
    /// <para>Purpose: Names the cargo in every case.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: One fixed id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SubUnitId FirstInfantry = BattleWorld.Id(UnitType.Infantry, 1);

    /// <summary>The id of the second infantry sub-unit aboard.</summary>
    /// <remarks>
    /// <para>Purpose: Names the second cargo in the cases with two.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: One fixed id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SubUnitId SecondInfantry = BattleWorld.Id(UnitType.Infantry, 2);

    /// <summary>Builds the reference's battle: an air unit with infantry aboard and an enemy on the target.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A battle on plain ground with the origin and target cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cargo">How many infantry sub-units ride on the air unit, one or two.</param>
    private static (BattleContext Context, HexCell Origin, HexCell Target) Scene(int cargo = 1)
    {
        var world = BattleWorld.Start();
        HexCell origin = world.Center;
        HexCell target = FireFixtures.Ring(world, origin, 1)[0];
        List<SubUnit> units =
        [
            BattleWorld.Sub(world.Human, UnitType.Air, 1, origin),
            BattleWorld.Sub(world.Human, UnitType.Infantry, 1, origin, AirId),
            BattleWorld.Sub(world.Ai, UnitType.Infantry, 11, target),
        ];
        if (cargo == 2)
        {
            units.Add(BattleWorld.Sub(world.Human, UnitType.Infantry, 2, origin, AirId));
        }

        return (FireFixtures.Over(world.With([.. units]), FireFixtures.Terrain([])), origin, target);
    }

    /// <summary>Makes dice that always hit or always miss.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's die that returns 1 or 100.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A draw of 0 gives face 1 and a draw of 0.99 gives face 20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static BattleDice Dice(bool hit) => new(new ScriptedRandomSource(hit ? 0.0 : 0.99));

    /// <summary>Makes a drop order of the air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: One order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static BeatDrop Drop(HexCell target) => new(AirId, target);

    /// <summary>Lands the infantry when no die hits and leaves the air unit at its base.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "a miss lands the infantry and leaves the air unit on its cell".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The infantry stands on the target with no carrier and the move returns to base.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissLandsTheInfantryAndLeavesTheAirUnitOnItsCell()
    {
        (BattleContext context, HexCell origin, HexCell target) = Scene();

        AirDropResult result = BattleAirDrops.Resolve(context, [Drop(target)], new HashSet<SubUnitId>(), Dice(false), new SubUnitHits(context.State.Settings));

        SubUnit infantry = result.Units.First(unit => unit.Id == FirstInfantry);
        Assert.Equal(target, infantry.Cell);
        Assert.Null(infantry.EmbarkedOn);
        Assert.Equal(origin, result.Units.First(unit => unit.Id == AirId).Cell);
        Assert.True(result.Moves[0].ReturnsToBase);
        Assert.Equal([FirstInfantry], result.Moves[0].Infantry);
        Assert.Empty(result.Removed);
    }

    /// <summary>Refuses a fortified cell and names the cargo sentence when no infantry is aboard.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "a fortified cell is refused, and missing cargo is still the cargo sentence".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The fortification sentence for a unit with cargo, and the cargo sentence for one without. The target check alone still says fortified.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFortifiedCellIsRefusedAndMissingCargoIsStillTheCargoSentence()
    {
        (BattleContext context, HexCell origin, HexCell target) = Scene();
        BattleContext fortified = context with { Battle = context.Battle with { FortificationOwners = context.Battle.FortificationOwners.Add(target, BattleWorld.Start().Ai) } };
        BattleContext empty = fortified with { Battle = fortified.Battle with { SubUnits = [.. fortified.Battle.SubUnits.Where(unit => unit.Id != FirstInfantry)] } };

        Assert.Equal(FerryAirportRules.FortifiedCellBlocked, BattleAirDrops.Refusal(fortified, AirId, target));
        Assert.Equal(BattleAirDrops.NeedsInfantry, BattleAirDrops.Refusal(empty, AirId, target));
        Assert.Equal(FerryAirportRules.FortifiedCellBlocked, BattleAirDrops.TargetRefusal(empty, BattleWorld.Start().Human, origin, target));
    }

    /// <summary>Loses the air unit and its infantry when return fire hits.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "return fire removes the air unit and the infantry".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Neither is left, the move does not return, and it lists no infantry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReturnFireRemovesTheAirUnitAndTheInfantry()
    {
        (BattleContext context, _, HexCell target) = Scene();

        AirDropResult result = BattleAirDrops.Resolve(context, [Drop(target)], new HashSet<SubUnitId>(), Dice(true), new SubUnitHits(context.State.Settings));

        Assert.DoesNotContain(result.Units, unit => unit.Id == AirId || unit.Id == FirstInfantry);
        Assert.False(result.Moves[0].ReturnsToBase);
        Assert.Empty(result.Moves[0].Infantry);
        Assert.Equal(AirId, Assert.Single(result.ReturnFireKills.Where(kill => kill.Victim == AirId)).Victim);
    }

    /// <summary>Lands every infantry sub-unit aboard.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "a battle drop lands every infantry sub-unit aboard".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both stand on the target with no carrier, in id order in the move.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleDropLandsEveryInfantrySubUnitAboard()
    {
        (BattleContext context, _, HexCell target) = Scene(2);

        AirDropResult result = BattleAirDrops.Resolve(context, [Drop(target)], new HashSet<SubUnitId>(), Dice(false), new SubUnitHits(context.State.Settings));

        foreach (SubUnitId id in new[] { FirstInfantry, SecondInfantry })
        {
            SubUnit unit = result.Units.First(row => row.Id == id);
            Assert.Equal(target, unit.Cell);
            Assert.Null(unit.EmbarkedOn);
        }

        Assert.Equal([FirstInfantry, SecondInfantry], result.Moves[0].Infantry);
    }

    /// <summary>Loses every infantry sub-unit aboard when the drop is shot down.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "a shot-down battle drop loses every infantry sub-unit aboard".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The air unit and both infantry are gone, and all three are in the removed list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShotDownBattleDropLosesEveryInfantrySubUnitAboard()
    {
        (BattleContext context, _, HexCell target) = Scene(2);

        AirDropResult result = BattleAirDrops.Resolve(context, [Drop(target)], new HashSet<SubUnitId>(), Dice(true), new SubUnitHits(context.State.Settings));

        Assert.DoesNotContain(result.Units, unit => unit.Id == AirId || unit.Id == FirstInfantry || unit.Id == SecondInfantry);
        Assert.Equal([AirId, FirstInfantry, SecondInfantry], result.Removed.Select(unit => unit.Id));
    }

    /// <summary>Needs infantry aboard.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's case "a battle drop with no infantry aboard needs infantry aboard".</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The cargo sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleDropWithNoInfantryAboardNeedsInfantryAboard()
    {
        (BattleContext context, _, HexCell target) = Scene();
        BattleContext bare = context with { Battle = context.Battle with { SubUnits = [.. context.Battle.SubUnits.Where(unit => unit.Id != FirstInfantry)] } };

        Assert.Equal(BattleAirDrops.NeedsInfantry, BattleAirDrops.Refusal(bare, AirId, target));
    }

    /// <summary>Skips a drop of an air unit that strikes in the same beat, and refuses its own cell.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's skip rules and the target sentence for the air unit's own hex.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A striking air unit does not drop, and the own cell is refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrikingAirUnitDoesNotDropAndTheOwnCellIsRefused()
    {
        (BattleContext context, HexCell origin, HexCell target) = Scene();

        AirDropResult result = BattleAirDrops.Resolve(context, [Drop(target)], new HashSet<SubUnitId> { AirId }, Dice(false), new SubUnitHits(context.State.Settings));

        Assert.Empty(result.Moves);
        Assert.Equal("Air drop cannot target the air unit's own hex.", BattleAirDrops.Refusal(context, AirId, origin));
        Assert.Equal("Only air units can air drop", BattleAirDrops.Refusal(context, FirstInfantry, target));
        Assert.Equal("Unknown unit", BattleAirDrops.Refusal(context, SecondInfantry, target));
    }

    /// <summary>Checks a group of drops for the side that gives the order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>validateTacticalAirDropGroup</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No units, a unit of another side, and a good order give the reference's answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheGroupCheckNamesTheFirstProblem()
    {
        var world = BattleWorld.Start();
        (BattleContext context, _, HexCell target) = Scene();

        Assert.Equal("No selected units for air drop", BattleAirDrops.ValidateGroup(context, [], target, world.Human).Reason);
        Assert.Equal("That unit is not yours.", BattleAirDrops.ValidateGroup(context, [AirId], target, world.Ai).Reason);
        Assert.True(BattleAirDrops.ValidateGroup(context, [AirId, AirId], target, world.Human).IsValid);
    }

    /// <summary>Drops the ferry orders of units that drop and do not strike.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>withoutFerryForDroppedUnits</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ferry of the dropping unit is removed. A striking unit keeps its ferry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFerryOrderOfADroppingUnitIsDroppedUnlessItStrikes()
    {
        (_, HexCell origin, HexCell target) = Scene();
        ImmutableArray<BeatFerry> ferries = [new BeatFerry(AirId, target)];
        ImmutableArray<BeatDrop> drops = [Drop(target)];

        Assert.Empty(BattleAirDrops.WithoutFerryForDroppedUnits(ferries, drops, new HashSet<SubUnitId>()));
        Assert.Equal(ferries, BattleAirDrops.WithoutFerryForDroppedUnits(ferries, drops, new HashSet<SubUnitId> { AirId }));
        Assert.Equal(ferries, BattleAirDrops.WithoutFerryForDroppedUnits(ferries, [], new HashSet<SubUnitId>()));
        Assert.NotEqual(origin, target);
    }
}
