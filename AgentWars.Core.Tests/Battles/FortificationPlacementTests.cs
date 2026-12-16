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

/// <summary>Fortified cells at the opening of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests of the same name, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FortificationPlacementTests
{
    /// <summary>Fortified cells keep the order of the opening cells.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: the fortified cells of an owner come in the order of the opening cells, and an empty record gives none.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FortifiedCellsKeepTheOrderOfTheOpeningCells()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell[] cells = [.. world.Core.Take(3)];
        Dictionary<HexCell, Owner> owners = new() { [cells[2]] = world.Human, [cells[0]] = world.Human, [cells[1]] = world.Ai };

        Assert.Equal([cells[0], cells[2]], FortificationPlacement.CellsOf(cells, owners, world.Human));
        Assert.Empty(FortificationPlacement.CellsOf(cells, new Dictionary<HexCell, Owner>(), world.Human));
    }

    /// <summary>Another owners fortified cell is not passable.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherOwnersFortifiedCellIsNotPassable()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell cell = world.Core[0];
        Dictionary<HexCell, Owner> owners = new() { [cell] = world.Human };

        Assert.True(FortificationPlacement.Passable(cell, world.Human, owners, _ => true));
        Assert.False(FortificationPlacement.Passable(cell, world.Ai, owners, _ => true));
        Assert.False(FortificationPlacement.Passable(cell, world.Human, owners, _ => false));
        Assert.True(FortificationPlacement.Passable(world.Core[1], world.Ai, owners, _ => true));
    }

    /// <summary>Parents are ordered missiles then the defender then everyone else.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ParentsAreOrderedMissilesThenTheDefenderThenEveryoneElse()
    {
        BattleWorld world = BattleWorld.Start();
        MatchUnit Unit(Owner owner, UnitType type, int number) => MercenaryFixture.Unit(world.State, owner, world.State.Seats.First(seat => Owner.Of(seat.Id) == owner).Code, type, world.Hex, number);
        MatchUnit attackerInfantry = Unit(world.Ai, UnitType.Infantry, 11);
        MatchUnit defenderInfantry = Unit(world.Human, UnitType.Infantry, 12);
        MatchUnit missile = Unit(world.Ai, UnitType.Missile, 13);

        List<MatchUnit> ordered = FortificationPlacement.OrderParents([attackerInfantry, defenderInfantry, missile], world.Human);

        Assert.Equal([missile.Id, defenderInfantry.Id, attackerInfantry.Id], ordered.Select(unit => unit.Id));
    }

    /// <summary>The defender takes the first free passable fortified cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: held, impassable and claimed cells are passed over.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheDefenderTakesTheFirstFreePassableFortifiedCell()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell[] cells = [.. world.Core.Take(4)];
        Dictionary<HexCell, Owner> claims = new() { [cells[2]] = world.Ai };

        HexCell? taken = FortificationPlacement.TakeFor(cells, new HashSet<HexCell> { cells[0] }, cell => cell != cells[1], claims, world.Human);

        Assert.Equal(cells[3], taken);
        Assert.Equal(world.Human, claims[cells[3]]);
    }

    /// <summary>Fortified cells map to the controller of their hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning for core and margin cells.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FortifiedCellsMapToTheControllerOfTheirHex()
    {
        BattleWorld world = BattleWorld.Start();
        HexCell core = world.Core[0];
        HexCell margin = world.Cells.First(cell => !world.Core.Contains(cell));
        HexCell marginHex = world.Map.Profile.Resolutions.StrategicParentCell(margin);
        MatchState state = world.State with
        {
            FortifiedCells = world.State.FortifiedCells.SetItem(world.Hex, [core]).SetItem(marginHex, [margin]),
            Control = world.State.Control.SetItem(world.Hex, world.Human).SetItem(marginHex, world.Ai),
        };

        ImmutableSortedDictionary<HexCell, Owner> owners = FortificationPlacement.Owners(world.Map, state, world.Cells);

        Assert.Equal(world.Human, owners[core]);
        Assert.Equal(world.Ai, owners[margin]);
        Assert.False(FortificationPlacement.Owners(world.Map, state with { Control = state.Control.Remove(world.Hex) }, world.Cells).ContainsKey(core));
    }
}
