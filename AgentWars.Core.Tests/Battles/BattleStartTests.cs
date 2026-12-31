using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Placing a battle with the units of two sides in a hex.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests of the same name, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleStartTests
{
    /// <summary>Moves every unit of both seats into the human seat's home hex.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a hex that both sides stand in, which is what a battle needs.</para>
    /// <para>When to use: At the start of a placement test.</para>
    /// <para>Expected outcome: A state in which the hex holds units of the human seat and of the AI seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The world.</param>
    private static MatchState Contested(BattleWorld world) =>
        world.State with { Units = [.. world.State.Units.Select(unit => unit with { Cell = world.Hex })] };

    /// <summary>Moves the units of some seats into one hex.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a hex that several sides stand in.</para>
    /// <para>When to use: By the test of three owners.</para>
    /// <para>Expected outcome: A state in which the first home units of the first seats are in the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="hex">The hex.</param>
    /// <param name="seats">How many seats to move in.</param>
    private static MatchState Crowd(MatchState state, HexCell hex, int seats)
    {
        HashSet<Owner> owners = [.. state.Seats.Take(seats).Select(seat => Owner.Of(seat.Id))];
        return state with { Units = [.. state.Units.Select(unit => owners.Contains(unit.Owner) ? unit with { Cell = hex } : unit)] };
    }

    /// <summary>A damaged unit brings all its sub-units, each with the steps the unit has lost.</summary>
    [Fact]
    public void ADamagedUnitBringsAllItsSubUnitsWithItsLostSteps()
    {
        BattleWorld world = BattleWorld.Start();
        MatchState contested = Contested(world);
        MatchState state = contested with
        {
            Settings = contested.Settings with { StepLosses = true },
            Units = [.. contested.Units.Select(unit => unit.Type == UnitType.Armor ? unit with { StepsLost = 2 } : unit)],
        };

        BattlePlacement placed = BattleStart.Place(world.Map, state, world.Hex, new BattleId("tb-x"), new SeededRandomSources());

        SubUnit[] armor = [.. placed.Battle!.SubUnits.Where(unit => unit.Type == UnitType.Armor)];
        Assert.NotEmpty(armor);
        Assert.All(armor.GroupBy(unit => unit.Parent), group => Assert.Equal(BattleRanges.SubUnitCount(UnitType.Armor), group.Count()));
        Assert.All(armor, unit => Assert.Equal(2, unit.StepsLost));
    }

    /// <summary>An hex that is not a strategic cell is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: a cell of the tactical resolution is refused with the reference's text.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnHexThatIsNotAStrategicCellIsRefused()
    {
        BattleWorld world = BattleWorld.Start();

        BattlePlacement placed = BattleStart.Place(world.Map, Contested(world), world.Core[0], new BattleId("tb-x"), new SeededRandomSources());

        Assert.Null(placed.Battle);
        Assert.Equal(BattleStart.NotStrategic, placed.Failure);
    }

    /// <summary>A placement outside planning is refused unless resolution is allowed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two reference phase tests: a battle starts only in planning, or in resolution when the caller says so.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlacementOutsidePlanningIsRefusedUnlessResolutionIsAllowed()
    {
        BattleWorld world = BattleWorld.Start();
        MatchState resolving = Contested(world) with { Phase = MatchPhase.Resolving };

        BattlePlacement refused = BattleStart.Place(world.Map, resolving, world.Hex, new BattleId("tb-x"), new SeededRandomSources());
        BattlePlacement allowed = BattleStart.Place(world.Map, resolving, world.Hex, new BattleId("tb-x"), new SeededRandomSources(), true);

        Assert.Equal(BattleStart.NotPlanning, refused.Failure);
        Assert.NotNull(allowed.Battle);
    }

    /// <summary>Placement is the same for the same id and state.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference determinism test: the same id and state place the same sub-units from the same draws.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlacementIsTheSameForTheSameIdAndState()
    {
        BattleWorld world = BattleWorld.Start();
        MatchState state = Contested(world);
        var first = new RememberingRandomSources(new SeededRandomSources());
        var second = new RememberingRandomSources(new SeededRandomSources());

        Battle? one = BattleStart.Place(world.Map, state, world.Hex, new BattleId("tb-same"), first).Battle;
        Battle? two = BattleStart.Place(world.Map, state, world.Hex, new BattleId("tb-same"), second).Battle;

        Assert.NotNull(one);
        Assert.Equal(one.SubUnits, two?.SubUnits);
        Assert.Equal(first.Streams[0].Values, second.Streams[0].Values);
    }

    /// <summary>Placed counts are kept by parent.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference baseline test: the number placed for each parent is kept, since the end of the battle compares survivors with it.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlacedCountsAreKeptByParent()
    {
        BattleWorld world = BattleWorld.Start();

        Battle battle = Assert.IsType<Battle>(BattleStart.Place(world.Map, Contested(world), world.Hex, new BattleId("tb-counts"), new SeededRandomSources()).Battle);

        Assert.All(battle.InitialPlaced, pair => Assert.Equal(battle.SubUnits.Count(unit => unit.Id.Parent == pair.Key), pair.Value));
        Assert.Equal(battle.SubUnits.Length, battle.InitialPlaced.Values.Sum());
    }

    /// <summary>The terrain bonus is copied only while it is on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning for the terrain bonus and the other frozen levels.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTerrainBonusIsCopiedOnlyWhileItIsOn()
    {
        BattleWorld world = BattleWorld.Start();
        MatchState off = Contested(world);
        MatchState on = off with { Settings = off.Settings with { Bonuses = off.Settings.Bonuses with { Terrain = BonusLevel.Low, Weather = BonusLevel.Low, Tech = BonusLevel.High } } };

        Battle? without = BattleStart.Place(world.Map, off, world.Hex, new BattleId("tb-b"), new SeededRandomSources()).Battle;
        Battle? with = BattleStart.Place(world.Map, on, world.Hex, new BattleId("tb-b"), new SeededRandomSources()).Battle;

        Assert.False(without?.TerrainBonus);
        Assert.Null(without?.Weather);
        Assert.True(with?.TerrainBonus);
        Assert.NotNull(with?.Weather);
        Assert.Equal(BonusLevel.Low, with?.WeatherLevel);
        Assert.Equal(BonusLevel.High, with?.TechLevel);
    }

    /// <summary>Two ai owners place a battle and three owners do not.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: three owners in one hex are not a battle.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoAiOwnersPlaceABattleAndThreeOwnersDoNot()
    {
        (GameMap map, MatchState state) = MercenaryFixture.Start(false, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        HexCell hex = state.Seats[0].Home.Hexes[0];
        MatchState two = Crowd(state, hex, 2);
        MatchState three = Crowd(state, hex, 3);

        BattlePlacement placed = BattleStart.Place(map, two, hex, new BattleId("tb-ai"), new SeededRandomSources());
        BattlePlacement refused = BattleStart.Place(map, three, hex, new BattleId("tb-ai"), new SeededRandomSources());

        Assert.Equal(BattleShape.TwoParty, placed.Battle?.Parties.Shape);
        Assert.Equal(0, placed.Battle?.QuietBeatStreak);
        Assert.Equal(BattleStart.NotContested, refused.Failure);
    }

    /// <summary>Defenders take fortified core cells and attackers do not.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: the side that controls the hex holds its fortified core cells, and the other side is never placed on them.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DefendersTakeFortifiedCoreCellsAndAttackersDoNot()
    {
        BattleWorld world = BattleWorld.Start();
        MatchState state = Contested(world);
        HexCell fortified = world.Core[3];
        state = state with { FortifiedCells = state.FortifiedCells.SetItem(world.Hex, [fortified]), Control = state.Control.SetItem(world.Hex, world.Human) };

        Battle battle = Assert.IsType<Battle>(BattleStart.Place(world.Map, state, world.Hex, new BattleId("tb-fort"), new SeededRandomSources()).Battle);

        Assert.Equal(world.Human, battle.FortificationOwners[fortified]);
        Assert.DoesNotContain(battle.SubUnits, unit => unit.Cell == fortified && unit.Owner == world.Ai);
    }

    /// <summary>A unit that came from another hex starts on the side it came from.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the entry side: a parent with a previous hex draws a stream of its own and is ordered toward that hex.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitThatCameFromAnotherHexStartsOnTheSideItCameFrom()
    {
        BattleWorld world = BattleWorld.Start();
        MatchState state = Contested(world);
        MatchUnit mover = state.Units.First(unit => unit.Owner == world.Ai && unit.Cell == world.Hex);
        HexCell from = HexGrid.Disk(world.Hex, 1).First(cell => cell != world.Hex && world.Map.Hexes.ContainsKey(cell));
        var withMemory = new RememberingRandomSources(new SeededRandomSources());
        var without = new RememberingRandomSources(new SeededRandomSources());

        BattleStart.Place(world.Map, state with { PreviousHexes = state.PreviousHexes.SetItem(mover.Id, from) }, world.Hex, new BattleId("tb-prev"), withMemory);
        BattleStart.Place(world.Map, state, world.Hex, new BattleId("tb-prev"), without);

        Assert.Equal(without.Streams.Count + 1, withMemory.Streams.Count);
        Assert.Equal(StableHash.Of($"tb-prev|{mover.Id}"), withMemory.Streams[1].Stream.Seed);
    }

    /// <summary>A placed mercenary parent keeps its mark.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's copy of the mercenary mark onto the sub-units of its parent.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlacedMercenaryParentKeepsItsMark()
    {
        BattleWorld world = BattleWorld.Start();
        MatchState state = Contested(world);
        MatchUnit parent = state.Units.First(unit => unit.Owner == world.Ai && unit.Cell == world.Hex);
        state = state with { Units = [.. state.Units.Select(unit => unit.Id == parent.Id ? unit with { IsMercenary = true } : unit)] };

        Battle battle = Assert.IsType<Battle>(BattleStart.Place(world.Map, state, world.Hex, new BattleId("tb-merc"), new SeededRandomSources()).Battle);

        Assert.All(battle.SubUnits.Where(unit => unit.Id.Parent == parent.Id), unit => Assert.True(unit.IsMercenary));
    }
}
