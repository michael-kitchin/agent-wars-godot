using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Battles.Fire;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles.Air;

/// <summary>Tests the air strikes of a battle on units and on infrastructure.</summary>
/// <remarks>
/// <para>Purpose: Proves the order of the dice and the casualties of the reference's <c>resolveTacticalAirStrikeAgainstUnitsOnSubUnits</c> and of the infrastructure branch of its air phase. A draw of 0 is a face of 1 and hits, and a draw of 0.99 is a face of 20 and misses.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AirStrikeTests
{
    /// <summary>The id of the striking air sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: Names the striker in every case.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: One fixed id.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SubUnitId AirId = BattleWorld.Id(UnitType.Air, 1);

    /// <summary>Turns kill rows into text.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the kills without comparing their arrays by reference.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: One text for each row, the victim then its killers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string[] Text(IEnumerable<BattleKill> kills) => [.. kills.Select(kill => $"{kill.Victim}<{string.Join(",", kill.Killers)}")];

    /// <summary>Makes the dice of a case from fixed draws.</summary>
    /// <remarks>
    /// <para>Purpose: Plays the draws in order and repeats the last.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: Dice over a scripted source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static BattleDice Dice(params double[] draws) => new(new ScriptedRandomSource(draws));

    /// <summary>Makes a hit ledger of the case's options.</summary>
    private static SubUnitHits Hits(BattleContext context) => new(context.State.Settings);

    /// <summary>Builds a battle with a striker at the center and enemies on the next cell.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: The context on plain ground, the striker and the target cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (BattleContext Context, SubUnit Air, HexCell Target) Scene(params UnitType[] defenders)
    {
        var world = BattleWorld.Start();
        HexCell target = FireFixtures.Ring(world, world.Center, 1)[0];
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, world.Center);
        IEnumerable<SubUnit> enemies = defenders.Select((type, index) => BattleWorld.Sub(world.Ai, type, 11 + index, target));
        return (FireFixtures.Over(world.With([air, .. enemies]), FireFixtures.Terrain([])), air, target);
    }

    /// <summary>Destroys the first victim in casualty order when the attack hits and no anti-air hits.</summary>
    /// <remarks>
    /// <para>Purpose: The victim pick: infantry before armor at equal defense, and a marked victim does not fire back.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the infantry is marked, with the striker as its killer, and two dice are recorded, because the victim does not fire back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHitDestroysTheFirstVictimInCasualtyOrder()
    {
        (BattleContext context, SubUnit air, HexCell target) = Scene(UnitType.Armor, UnitType.Infantry);
        BattleDice dice = Dice(0.0, 0.99, 0.99);
        var casualties = new AirCasualties();

        AirStrikeUnits.Resolve(context, context.Battle.SubUnits, air, target, (dice, casualties, Hits(context)), null);

        Assert.Equal([BattleWorld.Id(UnitType.Infantry, 12)], casualties.ToRemove);
        Assert.Equal(["h1-i12-s1<h1-a1-s1"], Text(casualties.ByAirStrike));
        Assert.Equal([DieRollKind.AirStrike, DieRollKind.AntiAir], dice.Rolls.Select(roll => roll.Kind));
        Assert.All(dice.Rolls, roll => Assert.Equal(target, roll.Cell));
    }

    /// <summary>Loses the striker to the first anti-air hit and rolls no further die.</summary>
    /// <remarks>
    /// <para>Purpose: Counter-fire stops at the first hit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A miss of the attack, one hit of anti-air, and the striker marked as shot down by that defender.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFirstAntiAirHitShootsTheStrikerDown()
    {
        (BattleContext context, SubUnit air, HexCell target) = Scene(UnitType.Armor, UnitType.Infantry);
        BattleDice dice = Dice(0.99, 0.0, 0.0);
        var casualties = new AirCasualties();

        AirStrikeUnits.Resolve(context, context.Battle.SubUnits, air, target, (dice, casualties, Hits(context)), null);

        Assert.Equal([AirId], casualties.ToRemove);
        Assert.Equal(["h1-a1-s1<h1-t11-s1"], Text(casualties.ByReturnFire));
        Assert.Equal(2, dice.Rolls.Count);
        Assert.Empty(casualties.ByAirStrike);
    }

    /// <summary>Spends the hit on a fortified cell and keeps the victim.</summary>
    /// <remarks>
    /// <para>Purpose: The absorb hook of the strike.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No victim is marked, and the hook is asked about the victim.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAbsorbedHitLeavesTheVictim()
    {
        (BattleContext context, SubUnit air, HexCell target) = Scene(UnitType.Infantry);
        var casualties = new AirCasualties();
        List<SubUnitId> asked = [];

        AirStrikeUnits.Resolve(context, context.Battle.SubUnits, air, target, (Dice(0.0, 0.99), casualties, Hits(context)), victim =>
        {
            asked.Add(victim.Id);
            return true;
        });

        Assert.Empty(casualties.ToRemove);
        Assert.Equal([BattleWorld.Id(UnitType.Infantry, 11)], asked);
    }

    /// <summary>Takes the cargo of a lost carrier with it and no sibling.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>markTacticalSubUnitCasualty</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ship and its infantry are marked once. A kill row is added for each only when killers are named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALostCarrierTakesItsCargoAndNoSibling()
    {
        var world = BattleWorld.Start();
        SubUnit ship = BattleWorld.Sub(world.Ai, UnitType.Naval, 11, world.Center);
        SubUnit cargo = BattleWorld.Sub(world.Ai, UnitType.Infantry, 12, world.Center, ship.Id);
        SubUnit sibling = BattleWorld.Sub(world.Ai, UnitType.Infantry, 13, world.Center);
        var casualties = new AirCasualties();

        casualties.MarkByAirStrike([ship, cargo, sibling], ship.Id, [AirId]);
        casualties.MarkByAirStrike([ship, cargo, sibling], ship.Id, [AirId]);
        casualties.MarkByAirStrike([ship, cargo, sibling], sibling.Id, []);

        Assert.Equal([ship.Id, cargo.Id, sibling.Id], casualties.ToRemove);
        Assert.Equal(["h1-n11-s1<h1-a1-s1", "h1-i12-s1<h1-a1-s1"], Text(casualties.ByAirStrike));
        casualties.ClearMarks();
        Assert.Empty(casualties.ToRemove);
        Assert.Equal(2, casualties.ByAirStrike.Count);
    }

    /// <summary>Rubbles the struck urban cell on a hit and rolls the counter-fire after it.</summary>
    /// <remarks>
    /// <para>Purpose: The urban branch of the infrastructure strike: an exact cell, a hit number of 3 for the counter-fire, and no random pick.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The cell is rubble, an urban event is returned, and two dice are rolled, the second with the infrastructure's number and no owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUrbanStrikeRubblesTheStruckCellAndMeetsCounterFire()
    {
        var world = BattleWorld.Start();
        (BattleContext found, HexCell urban) = RangedRubbleTests.Find(world, (hex, cell) => cell.IsUrban && !cell.IsAirport && !cell.IsSeaport);
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, urban);
        BattleContext context = found with { Battle = found.Battle with { SubUnits = [air] } };
        BattleDice dice = Dice(0.0, 0.99);
        var casualties = new AirCasualties();

        (MatchState state, InfrastructureEvent? lost) = BattleInfrastructure.Strike(context, world.State, air, (urban, StrikeTarget.Urban), (dice, casualties, Hits(context)));

        Assert.True(state.Rubble.ContainsKey(urban));
        Assert.Equal(new InfrastructureEvent(context.Battle.Hex, StrikeTarget.Urban, 1, 0), lost);
        Assert.Equal(2, dice.Rolls.Count);
        Assert.Equal(DieRollKind.CounterFire, dice.Rolls[1].Kind);
        Assert.Equal(3, dice.Rolls[1].Threshold);
        Assert.Null(dice.Rolls[1].Owner);
        Assert.Empty(casualties.ToRemove);
    }

    /// <summary>Loses the striker to the counter-fire of an airport, with no killer named.</summary>
    /// <remarks>
    /// <para>Purpose: The counter-fire numbers 7 for an airport and 3 for a seaport, and the loss without a kill row.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A hit at face 7 shoots the striker down and a miss at face 8 does not, and the airport's pick uses one raw draw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirportStrikeUsesAHitNumberOfSevenAndTakesOneRawDraw()
    {
        var world = BattleWorld.Start();
        (BattleContext found, HexCell airport) = RangedRubbleTests.Find(world, (hex, cell) => cell.IsAirport);
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, airport);
        BattleContext context = found with { Battle = found.Battle with { SubUnits = [air] } };
        var seven = new AirCasualties();
        var eight = new AirCasualties();
        BattleDice hit = Dice(0.0, 0.0, 0.3);
        BattleDice miss = Dice(0.0, 0.0, 0.35);

        (MatchState state, InfrastructureEvent? lost) = BattleInfrastructure.Strike(context, world.State, air, (airport, StrikeTarget.Airport), (hit, seven, Hits(context)));
        BattleInfrastructure.Strike(context, world.State, air, (airport, StrikeTarget.Airport), (miss, eight, Hits(context)));

        Assert.NotNull(lost);
        Assert.Equal(StrikeTarget.Airport, lost.Type);
        Assert.Equal(1, lost.ChangedRubbleCount);
        Assert.Equal(7, hit.Rolls[1].Threshold);
        Assert.Equal([AirId], seven.ToRemove);
        Assert.Empty(seven.ByAirStrike);
        Assert.Empty(eight.ToRemove);
        Assert.Contains(state.Rubble.Keys, key => key == airport || context.Area.IsCore(key));
    }

    /// <summary>Takes no die for a target off the core.</summary>
    /// <remarks>
    /// <para>Purpose: The core-only rule of the infrastructure strike.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No die is rolled and the state is the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrikeOffTheCoreRollsNothing()
    {
        var world = BattleWorld.Start();
        SubUnit air = BattleWorld.Sub(world.Human, UnitType.Air, 1, world.Center);
        BattleContext context = world.With(air);
        HexCell margin = context.Area.Cells.First(cell => !context.Area.IsCore(cell));
        BattleDice dice = Dice(0.0);

        (MatchState state, InfrastructureEvent? lost) = BattleInfrastructure.Strike(context, world.State, air, (margin, StrikeTarget.Urban), (dice, new AirCasualties(), Hits(context)));

        Assert.Empty(dice.Rolls);
        Assert.Same(world.State, state);
        Assert.Null(lost);
    }
}
