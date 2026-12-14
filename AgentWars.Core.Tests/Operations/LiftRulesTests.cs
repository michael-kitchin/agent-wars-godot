using System.Collections.Immutable;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Geometry;
using AgentWars.Core.Operations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Operations;

/// <summary>Tests the pure limits of lifts, ported from the reference's lift rule tests.</summary>
/// <remarks>
/// <para>Purpose: Proves the cap, the city order, the ship load, the ship count, the reinforcer count and the protected units.</para>
/// <para>When to use: Part of the operation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LiftRulesTests
{
    /// <summary>The seat that lifts troops in the cases.</summary>
    /// <remarks>
    /// <para>Purpose: Names the owner of the units and ships.</para>
    /// <para>When to use: Used when a case builds units or control.</para>
    /// <para>Expected outcome: Seat id 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Own = new(1);

    /// <summary>The seat on the other side in the cases.</summary>
    /// <remarks>
    /// <para>Purpose: Names the owner of enemy units and cities.</para>
    /// <para>When to use: Used when a case builds enemy units or control.</para>
    /// <para>Expected outcome: Seat id 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Enemy = new(2);

    /// <summary>The ground cap follows the share and never goes negative.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cap and share cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A campaign keeps a quarter, a seat with none half, and a posture share replaces the first.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheGroundCapFollowsTheCampaignShareAndNeverGoesNegative()
    {
        Assert.Equal(2, LiftRules.GroundCap(8, 0, LiftRules.ShareFor(true, null)));
        Assert.Equal(4, LiftRules.GroundCap(8, 0, LiftRules.ShareFor(false, null)));
        Assert.Equal(0, LiftRules.GroundCap(3, 0, LiftRules.ShareFor(true, null)));
        Assert.Equal(0, LiftRules.GroundCap(4, 10, LiftRules.ShareFor(false, null)));
        Assert.Equal(4, LiftRules.GroundCap(8, 0, LiftRules.ShareFor(true, 0.5)));
        Assert.Equal(4, LiftRules.GroundCap(8, 0, LiftRules.ShareFor(false, 0.25)));
        Assert.Equal(0.25, LiftRules.ShareFor(true, null));
        Assert.Equal(0.5, LiftRules.ShareFor(false, null));
        Assert.Equal(0.5, LiftRules.ShareFor(true, 0.5));
        Assert.Equal(0.5, LiftRules.ShareFor(false, 0.25));
    }

    /// <summary>A raid gets half the lift share while the campaign has stranded units.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the raid room case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 11, 0, 0, 2 and 1.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ARaidGetsHalfTheLiftShareWhileTheCampaignHasStrandedUnits()
    {
        Assert.Equal(0.5, LiftRules.RaidShareWhileStranded);
        Assert.Equal(11, LiftRules.RaidRoom(90, 0, 0.25));
        Assert.Equal(0, LiftRules.RaidRoom(90, 11, 0.25));
        Assert.Equal(0, LiftRules.RaidRoom(90, 26, 0.25));
        Assert.Equal(2, LiftRules.RaidRoom(8, 0, 0.5));
        Assert.Equal(1, LiftRules.RaidRoom(8, 0, 0.25));
    }

    /// <summary>Cities rank by size and then by hex, and the input stays as it was.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the ranking case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The large city, then the two small ones by hex.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void CitiesRankBySizeThenByHex()
    {
        var grid = new Campaigns.CampaignFixture();
        CampaignCity large = grid.City("m", 9);
        CampaignCity low = grid.City("a", 4, true, 3);
        CampaignCity high = grid.City("b", 4);
        CampaignCity[] input = [high, large, low];

        ImmutableArray<CampaignCity> ranked = LiftRules.RankCities(input);

        Assert.Equal(low.UrbanCells, ranked[1].UrbanCells);
        Assert.Equal(large, ranked[0]);
        Assert.Equal(low.Cell < high.Cell ? [large, low, high] : [large, high, low], ranked);
        Assert.Equal([high, large, low], input);
    }

    /// <summary>A ship is filled with armor first and then infantry, and every load is legal.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fill case: four infantry fit, two armor fit, and armor and two infantry fit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ids of the reference, in the order of the reference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void AShipIsFilledWithArmorFirstThenInfantryUpToFourSlots()
    {
        UnitId Inf(int number) => new(new SideCode(SeatKind.Ai, 1), UnitType.Infantry, number);
        UnitId Armor(int number) => new(new SideCode(SeatKind.Ai, 1), UnitType.Armor, number);

        Assert.Equal([Inf(1), Inf(2), Inf(3), Inf(4)], LiftRules.FillShip([Inf(5), Inf(3), Inf(1), Inf(4), Inf(2)]));
        Assert.Equal([Armor(1), Armor(2)], LiftRules.FillShip([Armor(3), Armor(1), Armor(2), Inf(1)]));
        Assert.Equal([Armor(2), Inf(1), Inf(2)], LiftRules.FillShip([Inf(3), Armor(2), Inf(1), Inf(2)]));
        Assert.Equal([Armor(2)], LiftRules.FillShip([Armor(2)]));
        Assert.Empty(LiftRules.FillShip([new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Naval, 1)]));
        Assert.Empty(LiftRules.FillShip([]));
    }

    /// <summary>The ship count takes four slots to a ship.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the ship count case, and checks that filling ships one after another uses exactly that many.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The counts of the reference.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void ShipsNeededCountsFourSlotsToAShip()
    {
        Assert.Equal(2, LiftRules.ShipsNeeded([UnitType.Infantry, UnitType.Infantry, UnitType.Infantry, UnitType.Armor]));
        Assert.Equal(0, LiftRules.ShipsNeeded([]));
        Assert.Equal(0, LiftRules.ShipsNeeded([UnitType.Naval]));
        Assert.Equal(1, LiftRules.ShipsNeeded([UnitType.Infantry, UnitType.Infantry, UnitType.Infantry, UnitType.Infantry]));
        Assert.Equal(2, LiftRules.ShipsNeeded([UnitType.Armor, UnitType.Armor, UnitType.Armor]));

        UnitType[][] mixes =
        [
            [.. Enumerable.Repeat(UnitType.Infantry, 5)],
            [UnitType.Armor, UnitType.Armor, UnitType.Armor],
            [UnitType.Armor, UnitType.Infantry, UnitType.Infantry, UnitType.Infantry],
            [UnitType.Armor, UnitType.Armor, .. Enumerable.Repeat(UnitType.Infantry, 5)],
            [.. Enumerable.Repeat(UnitType.Infantry, 8), UnitType.Armor],
            [UnitType.Armor, UnitType.Infantry, UnitType.Armor, UnitType.Infantry, UnitType.Armor, UnitType.Infantry, UnitType.Infantry],
            [UnitType.Infantry],
        ];
        foreach (UnitType[] mix in mixes)
        {
            List<UnitId> waiting = [.. mix.Select((type, index) => new UnitId(new SideCode(SeatKind.Ai, 1), type, index + 1))];
            int ships = 0;
            while (waiting.Count > 0)
            {
                ImmutableArray<UnitId> chosen = LiftRules.FillShip(waiting);
                Assert.NotEmpty(chosen);
                waiting.RemoveAll(chosen.Contains);
                ships++;
            }

            Assert.Equal(LiftRules.ShipsNeeded(mix), ships);
        }
    }

    /// <summary>One enemy land unit inside the arrival turns and outside the clear radius counts as a reinforcer.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reinforcer case: a ship, an own unit, a unit inside the radius and a unit too far do not count.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A count of 1.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void OneEnemyLandUnitInsideTheEtaAndOutsideTheClearRadiusCountsAsAReinforcer()
    {
        HexCell city = HexCell.Parse("831fa5fffffffff");
        HashSet<HexCell> used = [city];
        MatchUnit[] units =
        [
            Unit(2, UnitType.Infantry, 1, AtDistance(city, 3, used)),
            Unit(2, UnitType.Naval, 2, AtDistance(city, 3, used)),
            Unit(1, UnitType.Armor, 3, AtDistance(city, 3, used)),
            Unit(2, UnitType.Armor, 4, AtDistance(city, 1, used)),
            Unit(2, UnitType.Infantry, 5, AtDistance(city, 5, used)),
        ];

        Assert.Equal(1, LiftRules.CountObjectiveReinforcers(units, Own, city, 3));
    }

    /// <summary>Units beside an enemy, withheld units and defenders are protected.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the protection case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unit beside the enemy and the two kept units, and not the unit two hexes away.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void UnitsBesideAnEnemyWithheldUnitsAndDefendersAreProtected()
    {
        HexCell enemyHex = HexCell.Parse("831fa5fffffffff");
        HashSet<HexCell> used = [enemyHex];
        MatchUnit beside = Unit(1, UnitType.Infantry, 1, AtDistance(enemyHex, 1, used));
        MatchUnit twoAway = Unit(1, UnitType.Infantry, 2, AtDistance(enemyHex, 2, used));
        MatchUnit withheld = Unit(1, UnitType.Infantry, 3, AtDistance(enemyHex, 3, used));
        MatchUnit defender = Unit(1, UnitType.Infantry, 4, AtDistance(enemyHex, 4, used));
        MatchUnit[] units = [beside, twoAway, withheld, defender, Unit(2, UnitType.Infantry, 5, enemyHex)];

        HashSet<UnitId> protectedIds = LiftRules.ProtectedUnitIds(
            units,
            Own,
            (cell, radius) => units.Count(unit => unit.Owner.Seat == Enemy && HexRange.IsWithin(cell, unit.Cell, radius)),
            [defender.Id, withheld.Id]);

        Assert.Equal([beside.Id, withheld.Id, defender.Id], protectedIds.Order());
    }

    /// <summary>Makes a unit of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the units of the reinforcer and protection cases.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A unit of side 1 or 2 with the given ordinal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="side">The seat number, 1 or 2.</param>
    /// <param name="type">The unit type.</param>
    /// <param name="ordinal">The unit's ordinal.</param>
    /// <param name="cell">Where it stands.</param>
    private static MatchUnit Unit(int side, UnitType type, int ordinal, HexCell cell) =>
        new(new UnitId(new SideCode(SeatKind.Ai, side), type, ordinal), Owner.Of(new SeatId(side)), cell, new UnitOrigin(cell, null, TerrainKind.Plains, false), ordinal);

    /// <summary>Picks an unused hex at an exact distance.</summary>
    /// <remarks>
    /// <para>Purpose: The reinforcer count depends on the distance, not on a particular hex.</para>
    /// <para>When to use: By the cases of this class.</para>
    /// <para>Expected outcome: A hex in the disk of the distance and outside the next smaller disk.</para>
    /// <para>Exceptions: Throws when the ring has no unused hex.</para>
    /// </remarks>
    /// <param name="origin">The centre.</param>
    /// <param name="distance">The exact distance.</param>
    /// <param name="used">The hexes already taken. The pick is added.</param>
    private static HexCell AtDistance(HexCell origin, int distance, HashSet<HexCell> used)
    {
        HashSet<HexCell> closer = [.. HexGrid.Disk(origin, distance - 1)];
        HexCell cell = HexGrid.Disk(origin, distance).First(candidate => !closer.Contains(candidate) && !used.Contains(candidate));
        used.Add(cell);
        return cell;
    }
}
