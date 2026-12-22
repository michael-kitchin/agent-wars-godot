using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Battles.Fire;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Beats;

/// <summary>The contract cases of cleaning an opposing party's draft before a beat.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's tests of the draft cleaner: a no-op march is dropped, a march to another hex is kept, a named seat keeps its march and its exit flag, and an armor shot from the cell it leaves is legal.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SanitizeOpponentDraftTests
{
    /// <summary>Finds a hex next to a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a march a reachable destination.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: A neighbor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    private static HexCell Neighbor(HexCell cell) => HexGrid.Disk(cell, 1).First(candidate => candidate != cell);

    /// <summary>Builds a draft with one march.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each case short.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: Orders with one march and the exit flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The marching sub-unit.</param>
    /// <param name="to">The destination.</param>
    /// <param name="exit">Whether the draft asks to leave.</param>
    private static BeatOrders March(SubUnitId unit, HexCell to, bool exit = false) =>
        BeatOrders.None with { Moves = [new BeatMove(unit, to)], ExitBattle = exit };

    /// <summary>A march to the hex the unit stands on is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference case that drops a same-hex march, the guard against recycled stale drafts.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The cleaned draft is null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASameHexMarchIsDropped()
    {
        BattleWorld world = BattleWorld.Start();
        BattleContext context = world.On(TerrainKind.Coastal, 0, BattleWorld.Sub(world.Ai, UnitType.Naval, 1, world.Center));

        BeatOrders? result = OpponentDrafts.Sanitize(context, new MarchPlanCache(), March(BattleWorld.Id(UnitType.Naval, 1), world.Center), world.Ai);

        Assert.Null(result);
    }

    /// <summary>A march to another reachable hex is kept.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference case that keeps a march to a different hex.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: One march to the neighbor stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchToADifferentReachableHexIsKept()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell neighbor = Neighbor(world.Center);
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, world.Center));

        BeatOrders? result = OpponentDrafts.Sanitize(context, new MarchPlanCache(), March(BattleWorld.Id(UnitType.Infantry, 1), neighbor), world.Ai);

        Assert.Equal(neighbor, Assert.Single(Assert.IsType<BeatOrders>(result).Moves).To);
    }

    /// <summary>A named seat keeps its march, and an exit flag survives with no rows.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference case where the seat named to the cleaner is not the battle's opposing party.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The march is kept for the named seat, and a reply that only asks to leave keeps its flag and drops the march of a missing unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANamedSeatKeepsItsMarchAndItsExitFlag()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell neighbor = Neighbor(world.Center);
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, world.Center));
        context = context with { Battle = context.Battle with { Parties = new BattleParties(world.Ai, world.Human, BattleShape.TwoParty) } };

        BeatOrders? moved = OpponentDrafts.Sanitize(context, new MarchPlanCache(), March(BattleWorld.Id(UnitType.Infantry, 1), neighbor), world.Ai);
        BeatOrders? flagged = OpponentDrafts.Sanitize(context, new MarchPlanCache(), March(BattleWorld.Id(UnitType.Infantry, 9), neighbor, true), world.Ai);

        Assert.Single(Assert.IsType<BeatOrders>(moved).Moves);
        Assert.True(Assert.IsType<BeatOrders>(flagged).ExitBattle);
        Assert.Empty(flagged.Moves);
    }

    /// <summary>An armor shot at its march destination is legal from the cell it leaves.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference case of the ranged target check for armor that will move next to its target.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The check is valid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnArmorShotAtItsMoveDestinationIsLegalFromThePreMoveCell()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell neighbor = Neighbor(world.Center);
        BattleContext context = world.On(TerrainKind.Coastal, 1, BattleWorld.Sub(world.Ai, UnitType.Armor, 1, world.Center), BattleWorld.Sub(world.Human, UnitType.Infantry, 1, neighbor));

        BattleCheck result = RangedTargetValidation.Validate(context, [BattleWorld.Id(UnitType.Armor, 1)], neighbor, world.Ai);

        Assert.True(result.IsValid, result.Reason);
    }

    private static readonly SubUnitId Plane = BattleWorld.Id(UnitType.Air, 1);

    /// <summary>Makes a battle where the AI side has an air unit with infantry aboard, and the other side stands one hex away.</summary>
    private static (BattleContext Context, BattleWorld World, HexCell Origin, HexCell Target) Dropping()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell origin = world.Center;
        HexCell target = FireFixtures.Ring(world, origin, 1)[0];
        BattleContext context = FireFixtures.Over(world.With(
            BattleWorld.Sub(world.Ai, UnitType.Air, 1, origin),
            BattleWorld.Sub(world.Ai, UnitType.Infantry, 1, origin, Plane),
            BattleWorld.Sub(world.Human, UnitType.Infantry, 11, target)), FireFixtures.Terrain([]));
        return (context, world, origin, target);
    }

    /// <summary>Keeps an air drop that passes its check, even when it is the only row of the draft.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's cleaned draft was built without drops, so every drop of an AI side was lost (fixed).</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The draft is not null and holds the drop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALegalDropStaysAndADraftWithOnlyADropIsNotNull()
    {
        (BattleContext context, BattleWorld world, _, HexCell target) = Dropping();

        BeatOrders? result = OpponentDrafts.Sanitize(context, new MarchPlanCache(), BeatOrders.None with { Drops = [new BeatDrop(Plane, target)] }, world.Ai);

        Assert.Equal([new BeatDrop(Plane, target)], Assert.IsType<BeatOrders>(result).Drops);
    }

    /// <summary>Drops a drop that fails its check, and a drop of a unit that also strikes.</summary>
    /// <remarks>
    /// <para>Purpose: A drop is checked like any other row of the draft, and a striking unit does not drop.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: A drop on the unit's own hex leaves nothing, and a drop with a strike by the same unit keeps the strike only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnIllegalDropAndTheDropOfAStrikingUnitAreDropped()
    {
        (BattleContext context, BattleWorld world, HexCell origin, HexCell target) = Dropping();

        BeatOrders? onItself = OpponentDrafts.Sanitize(context, new MarchPlanCache(), BeatOrders.None with { Drops = [new BeatDrop(Plane, origin)] }, world.Ai);
        BeatOrders? both = OpponentDrafts.Sanitize(context, new MarchPlanCache(), BeatOrders.None with { Drops = [new BeatDrop(Plane, target)], Strikes = [new BeatStrike(Plane, target, AgentWars.Core.Orders.StrikeTarget.Units)] }, world.Ai);

        Assert.Null(onItself);
        Assert.Empty(Assert.IsType<BeatOrders>(both).Drops);
        Assert.Single(both.Strikes);
    }

    /// <summary>Keeps the ferry of a unit that the sweep left alone, and drops the ferry of a striking unit.</summary>
    /// <remarks>
    /// <para>Purpose: The ferry stays in the draft after the cleaning now that the sweep gives the ferrying unit no strike.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: The ferry is kept when the unit has no strike, and dropped when the draft itself strikes with the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFerryStaysAfterTheSweepAndGoesWhenTheSameUnitStrikes()
    {
        (BattleContext context, BattleWorld world, HexCell origin, HexCell target) = Dropping();
        HexCell airport = FireFixtures.Ring(world, origin, 1)[1];
        context = context with { Battle = context.Battle with { Airports = [origin, airport] } };
        BeatFerry ferry = new(Plane, airport);
        BeatOrders draft = BeatOrders.None with { Ferries = [ferry] };

        BeatOrders? swept = RangedTargets.WithTempo(context, draft, new HashSet<UnitId>(), world.Ai, new HashSet<AgentWars.Core.Seats.SeatId>());
        BeatOrders? cleaned = OpponentDrafts.Sanitize(context, new MarchPlanCache(), swept, world.Ai);

        Assert.Empty(swept!.Strikes);
        Assert.Equal([ferry], Assert.IsType<BeatOrders>(cleaned).Ferries);
        BeatOrders? striking = OpponentDrafts.Sanitize(context, new MarchPlanCache(), draft with { Strikes = [new BeatStrike(Plane, target, AgentWars.Core.Orders.StrikeTarget.Units)] }, world.Ai);
        Assert.Empty(Assert.IsType<BeatOrders>(striking).Ferries);
    }
}
