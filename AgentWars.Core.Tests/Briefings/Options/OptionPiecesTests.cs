using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Options;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Briefings.Options;

/// <summary>Checks the parts of the options table one at a time.</summary>
/// <remarks>
/// <para>Purpose: Pins the rules of the index, the partition and the rows on a small match.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: All cases pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OptionPiecesTests
{
    /// <summary>Infrastructure counts are written as urban hexes, fortified, seaports and airports, with proper plurals.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the order and the wording of the infrastructure cell of the options table, whatever order the counts are given in.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: "1 urban hex, 2 fortified, 1 seaport, 3 airports" for mixed counts, "5 urban hexes" for urban alone, and null when everything is zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void InfrastructureReadsInTheFixedOrder()
    {
        Assert.Equal("1 urban hex, 2 fortified, 1 seaport, 3 airports", ActionIndex.Describe(new InfraCounts(1, 1, 3, 2)));
        Assert.Equal("5 urban hexes", ActionIndex.Describe(new InfraCounts(5, 0, 0, 0)));
        Assert.Null(ActionIndex.Describe(default));
    }

    /// <summary>An air unit with an enemy in range gets one air strike row for that hex and no ferry row.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the air unit's row rules on a small match with one enemy infantry unit placed on land.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A single row for the enemy hex with the air strike action and the enemy summary "1 infantry", and no row of that unit that lists a ferry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirUnitStrikesAnEnemyInRangeAndDoesNotFerryWhileItStrikes()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell near = fixture.Land(true);
        OrderFixture with = fixture.WithEnemy(near);
        CommanderView view = CommanderView.For(with.Map, with.State, OrderFixture.One);
        var rows = OptionRows.Collect(ActionIndex.For(view), null);
        string air = with.Air.Id.ToString();
        OptionTableRow strike = Assert.Single(rows, row => row.UnitId == air && row.Target == near);
        Assert.Equal(OptionRows.AirStrike, strike.Actions);
        Assert.Equal("1 infantry", strike.EnemySummary);
        Assert.DoesNotContain(rows, row => row.UnitId == air && row.Actions.Contains(OptionRows.Ferry, StringComparison.Ordinal));
    }

    /// <summary>An armor unit on a hex next to an enemy gets a row for that enemy that includes a ranged attack.</summary>
    /// <remarks>
    /// <para>Purpose: Pins that ranged attacks are offered to armor at the adjacent range, not only at a distance.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: Exactly one row of the armor unit targets the enemy hex, and its actions contain the ranged label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnArmoredUnitBesideAnEnemyListsARangedAttack()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell enemy = fixture.Land(true);
        HexCell beside = HexGrid.Disk(enemy, 1).First(cell => cell != enemy && fixture.Map.Hexes.ContainsKey(cell) && !fixture.State.Units.Any(unit => unit.Cell == cell));
        (OrderFixture own, MatchUnit armor) = fixture.WithOwn(beside, UnitType.Armor, 70);
        OrderFixture with = own.WithEnemy(enemy);
        CommanderView view = CommanderView.For(with.Map, with.State, OrderFixture.One);
        var rows = OptionRows.Collect(ActionIndex.For(view), null);
        OptionTableRow row = Assert.Single(rows, candidate => candidate.UnitId == armor.Id.ToString() && candidate.Target == enemy);
        Assert.Contains(OptionRows.Ranged, row.Actions, StringComparison.Ordinal);
    }

    /// <summary>Hexes are split into the homeland, the nearest ring and the rest.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the three groups that the options table uses to choose which hexes to list first.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: With the base outside the homeland list, nothing is homeland, the ring at distance one is nearest and the ring at distance two is other. With the base in the homeland, it comes back alone as homeland, and with no homeland every hex is other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePartitionPutsHomelandFirstAndTheNearestHexesNext()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell home = fixture.Base;
        HexCell[] ring = [.. HexGrid.Disk(home, 2).Where(cell => HexRange.Distance(home, cell) == 2)];
        HexCell[] inner = [.. HexGrid.Disk(home, 1).Where(cell => cell != home)];
        (List<HexCell> homeland, List<HexCell> nearest, List<HexCell> other) = HexPartition.Split([.. ring, .. inner], [home]);
        Assert.Empty(homeland);
        Assert.Equal(inner.Length, nearest.Count);
        Assert.Equal(ring.Length, other.Count);
        (List<HexCell> inside, _, List<HexCell> rest) = HexPartition.Split([home, .. ring], [home]);
        Assert.Equal([home], inside);
        Assert.Equal(ring.Length, rest.Count);
        Assert.Equal(ring.Length, HexPartition.Split(ring, []).Other.Count);
    }

    /// <summary>Hexes are sorted by the latitude of their centers, lowest first.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the order in which the table lists hexes within a group.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: In the sorted disk around the base, each hex lies at or south of the one after it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HexesSortFromSouthToNorth()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        List<HexCell> sorted = HexPartition.SortByLocation(HexGrid.Disk(fixture.Base, 2));
        Assert.True(sorted.Zip(sorted.Skip(1)).All(pair => HexGrid.Center(pair.First).Latitude <= HexGrid.Center(pair.Second).Latitude));
    }
    /// <summary>An air unit offers an air drop on an enemy hex only when an infantry unit is on its hex to carry.</summary>
    /// <remarks>
    /// <para>Purpose: Pins the condition for the air drop action, which needs infantry to drop.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: With no infantry on the air unit's hex no row lists an air drop. After an own infantry unit is added on that hex, one row for the enemy hex lists the air strike and the air drop together.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirUnitListsADropOnlyWithInfantryAboardOrFreeOnItsHex()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        HexCell enemy = fixture.Land(true);
        OrderFixture without = fixture.WithEnemy(enemy);
        string air = fixture.Air.Id.ToString();
        Assert.DoesNotContain(Rows(without), row => row.UnitId == air && row.Actions.Contains(OptionRows.AirDrop, StringComparison.Ordinal));
        (OrderFixture withInfantry, _) = without.WithOwn(fixture.Base, UnitType.Infantry, 71);
        OptionTableRow drop = Assert.Single(Rows(withInfantry), row => row.UnitId == air && row.Target == enemy);
        Assert.Equal($"{OptionRows.AirStrike}, {OptionRows.AirDrop}", drop.Actions);
    }

    /// <summary>An infantry unit that is aboard a ship appears in no row of the table.</summary>
    /// <remarks>
    /// <para>Purpose: Pins that cargo takes no orders of its own, so the table must not offer it moves.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: With an infantry unit and a naval unit on the base hex and the infantry set to ride the ship, no row names the infantry unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEmbarkedInfantryUnitIsOfferedNoMove()
    {
        OrderFixture fixture = OrderFixture.Start(false);
        (OrderFixture withShip, MatchUnit ship) = fixture.WithOwn(fixture.Base, UnitType.Naval, 72);
        (OrderFixture withCargo, MatchUnit cargo) = withShip.WithOwn(fixture.Base, UnitType.Infantry, 73);
        OrderFixture aboard = withCargo with { State = withCargo.State with { Units = [.. withCargo.State.Units.Select(unit => unit.Id == cargo.Id ? unit with { Carrier = ship.Id } : unit)] } };
        Assert.DoesNotContain(Rows(aboard), row => row.UnitId == cargo.Id.ToString());
    }

    /// <summary>Collects the option rows of the first seat for a fixture.</summary>
    /// <remarks>
    /// <para>Purpose: Saves the tests from repeating the view and index set-up.</para>
    /// <para>When to use: By the tests that look at which rows a unit gets after they change the fixture.</para>
    /// <para>Expected outcome: The merged rows of the first seat's units, from the fixture's state, with no campaign plan.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fixture">The map and state to read.</param>
    private static System.Collections.Immutable.ImmutableArray<OptionTableRow> Rows(OrderFixture fixture) =>
        OptionRows.Collect(ActionIndex.For(CommanderView.For(fixture.Map, fixture.State, OrderFixture.One)), null);
}
