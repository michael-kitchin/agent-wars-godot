using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Movement;

/// <summary>Tests the land, armor and naval movement rules on small boards.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's land traversal, armor stop and naval edge tests that fit the port's types.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every case gives the reference's answer.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MovementRuleTests
{
    /// <summary>The three cells of a chain that the armor cases use.</summary>
    /// <remarks>
    /// <para>Purpose: The origin, a neighbor and a cell two steps away that is not next to the origin.</para>
    /// <para>When to use: By the armor tests.</para>
    /// <para>Expected outcome: Three cells in a line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (HexCell Origin, HexCell Mid, HexCell Far) Chain()
    {
        HexCell origin = MovementBoard.Center;
        ImmutableArray<HexCell> ring = HexGrid.Disk(origin, 1);
        HexCell mid = ring.First(cell => cell != origin);
        HexCell far = HexGrid.Disk(mid, 1).First(cell => cell != mid && cell != origin && !ring.Contains(cell));
        return (origin, mid, far);
    }

    /// <summary>A land step needs a shared continent or island and a destination that is less than 85 percent water.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's edge cases for shared IDs and the water limit.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The answers the reference gives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LandStepNeedsASharedLandMassAndADryEnoughDestination()
    {
        (HexCell a, HexCell b, _) = Chain();
        StrategicHex Hex(HexCell cell, double water, int[] continents, int[] islands) =>
            new(cell, TerrainKind.Plains, HexRole.MemberLand, new LandMass(water, [.. continents], [.. islands]), default);

        MovementGround shared = MovementBoard.Create([Hex(a, 0, [1], []), Hex(b, 0, [1], [])]);
        MovementGround islandShared = MovementBoard.Create([Hex(a, 0, [], [4]), Hex(b, 0, [2], [4])]);
        MovementGround different = MovementBoard.Create([Hex(a, 0, [1], []), Hex(b, 0, [2], [])]);
        MovementGround wet = MovementBoard.Create([Hex(a, 0, [1], []), Hex(b, 85, [1], [])]);
        MovementGround almostWet = MovementBoard.Create([Hex(a, 0, [1], []), Hex(b, 84.9, [1], [])]);
        MovementGround wetOrigin = MovementBoard.Create([Hex(a, 99, [1], []), Hex(b, 0, [1], [])]);
        MovementGround noIds = MovementBoard.Create([Hex(a, 0, [], []), Hex(b, 0, [], [])]);

        Assert.True(LandMovement.CanStep(shared, a, b));
        Assert.True(LandMovement.CanStep(islandShared, a, b));
        Assert.False(LandMovement.CanStep(different, a, b));
        Assert.False(LandMovement.CanStep(wet, a, b));
        Assert.True(LandMovement.CanStep(almostWet, a, b));
        Assert.True(LandMovement.CanStep(wetOrigin, a, b));
        Assert.False(LandMovement.CanStep(noIds, a, b));
        Assert.False(LandMovement.CanStep(shared, a, HexCell.Parse("83391bfffffffff")));
        Assert.True(LandMovement.CanOccupy(shared, a));
        Assert.False(LandMovement.CanOccupy(noIds, a));
    }

    /// <summary>Armor stops on entering a rugged hex, and can leave one it already stands on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's armor stop cases, with infantry as the control.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Armor reaches the middle hex and not the far one, infantry reaches only the middle in one step, and armor on the middle hex can leave.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArmorStopsOnARuggedHexAndCanLeaveOne()
    {
        (HexCell origin, HexCell mid, HexCell far) = Chain();
        MovementGround ground = MovementBoard.Create(
        [
            MovementBoard.Land(origin),
            MovementBoard.Land(mid, new HexTraits(true, false, false)),
            MovementBoard.Land(far),
        ]);

        ImmutableArray<HexCell> armor = OneTurnMoves.Destinations(ground, UnitType.Armor, origin, OneTurnMoves.RangeOf(UnitType.Armor));
        Assert.Contains(mid, armor);
        Assert.DoesNotContain(far, armor);
        Assert.Contains(origin, OneTurnMoves.Destinations(ground, UnitType.Armor, mid, OneTurnMoves.RangeOf(UnitType.Armor)));
        Assert.Contains(far, OneTurnMoves.Destinations(ground, UnitType.Armor, mid, OneTurnMoves.RangeOf(UnitType.Armor)));

        MovementGround open = MovementBoard.Create([MovementBoard.Land(origin), MovementBoard.Land(mid), MovementBoard.Land(far)]);
        Assert.Contains(far, OneTurnMoves.Destinations(open, UnitType.Armor, origin, OneTurnMoves.RangeOf(UnitType.Armor)));
        Assert.DoesNotContain(far, OneTurnMoves.Destinations(open, UnitType.Infantry, origin, OneTurnMoves.RangeOf(UnitType.Infantry)));
    }

    /// <summary>Arctic and city hexes stop armor as well.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the union of the three traits in the walk.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The far hex is out of reach when the middle one is arctic or a city.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ArcticAndCityHexesStopArmorToo()
    {
        (HexCell origin, HexCell mid, HexCell far) = Chain();
        foreach (HexTraits traits in new[] { new HexTraits(false, true, false), new HexTraits(false, false, true) })
        {
            MovementGround ground = MovementBoard.Create([MovementBoard.Land(origin), MovementBoard.Land(mid, traits), MovementBoard.Land(far)]);
            Assert.DoesNotContain(far, OneTurnMoves.Destinations(ground, UnitType.Armor, origin, OneTurnMoves.RangeOf(UnitType.Armor)));
        }
    }

    /// <summary>A ship may stand on open water and on a land seaport, and not on other land.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's occupancy and land seaport cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The answers the reference gives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShipsMayStandOnWaterCoastAndLandSeaports()
    {
        (HexCell a, HexCell b, HexCell c) = Chain();
        MovementGround ground = MovementBoard.Create(
        [
            MovementBoard.Water(a),
            MovementBoard.Water(b, TerrainKind.Coastal),
            MovementBoard.Land(c, seaports: 1),
            MovementBoard.Land(HexGrid.Disk(c, 1).First(cell => cell != c && cell != b && cell != a), seaports: 0),
        ]);
        HexCell dry = HexGrid.Disk(c, 1).First(cell => cell != c && cell != b && cell != a);
        Assert.True(NavalMovement.CanOccupy(ground, a));
        Assert.True(NavalMovement.CanOccupy(ground, b));
        Assert.True(NavalMovement.CanOccupy(ground, c));
        Assert.True(NavalMovement.IsLandSeaport(ground, c));
        Assert.False(NavalMovement.IsLandSeaport(ground, a));
        Assert.False(NavalMovement.CanOccupy(ground, dry));
    }

    /// <summary>Two land seaports are never linked, and a ship never sails on through one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's edge cases for land seaports and checks the walk through them.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Water links to a land seaport in both directions, a land seaport links to nothing else, and a ship starting on one moves a single hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LandSeaportsLinkOnlyToOpenWaterAndEndAMove()
    {
        HexCell port = MovementBoard.Center;
        ImmutableArray<HexCell> ring = [.. HexGrid.Disk(port, 1).Where(cell => cell != port)];
        HexCell sea = ring[0];
        HexCell otherPort = ring[1];
        HexCell plains = ring[2];
        HexCell farSea = HexGrid.Disk(sea, 1).First(cell => cell != sea && cell != port && !ring.Contains(cell));
        MovementGround ground = MovementBoard.Create(
        [
            MovementBoard.Land(port, seaports: 1),
            MovementBoard.Water(sea),
            MovementBoard.Land(otherPort, seaports: 1),
            MovementBoard.Land(plains),
            MovementBoard.Water(farSea),
        ]);

        Assert.True(NavalMovement.CanStep(ground, sea, port));
        Assert.True(NavalMovement.CanStep(ground, port, sea));
        Assert.False(NavalMovement.CanStep(ground, port, otherPort));
        Assert.False(NavalMovement.CanStep(ground, port, plains));
        Assert.False(NavalMovement.CanStep(ground, sea, plains));

        Assert.Equal([port, sea], OneTurnMoves.Destinations(ground, UnitType.Naval, port, OneTurnMoves.RangeOf(UnitType.Naval)).Order().Where(cell => cell == port || cell == sea).ToImmutableArray());
        Assert.DoesNotContain(farSea, OneTurnMoves.Destinations(ground, UnitType.Naval, port, OneTurnMoves.RangeOf(UnitType.Naval)));
        Assert.Contains(farSea, OneTurnMoves.Destinations(ground, UnitType.Naval, sea, OneTurnMoves.RangeOf(UnitType.Naval)));
        Assert.Empty(OneTurnMoves.Destinations(ground, UnitType.Naval, plains, OneTurnMoves.RangeOf(UnitType.Naval)));
    }

    /// <summary>A seaport that was destroyed no longer lets a ship stand on its hex.</summary>
    /// <remarks>
    /// <para>Purpose: The ground takes the current infrastructure, not the map's.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same hex is a land seaport on the map's counts and not on the counts after bombing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADestroyedSeaportIsNoLongerALandSeaport()
    {
        HexCell port = MovementBoard.Center;
        MovementGround intact = MovementBoard.Create([MovementBoard.Land(port, seaports: 1)]);
        MovementGround bombed = intact with { Infrastructure = ImmutableDictionary<HexCell, HexInfrastructure>.Empty.Add(port, new HexInfrastructure(0, 0, 0)) };
        Assert.True(NavalMovement.IsLandSeaport(intact, port));
        Assert.False(NavalMovement.IsLandSeaport(bombed, port));
    }

    /// <summary>Air and missile units stay where they are.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a move order cannot change the hex of these two types.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the unit's own hex, and nothing when the hex is off the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirAndMissileUnitsDoNotChangeHex()
    {
        MovementGround ground = MovementBoard.Create([MovementBoard.Land(MovementBoard.Center)]);
        Assert.Equal([MovementBoard.Center], OneTurnMoves.Destinations(ground, UnitType.Air, MovementBoard.Center, OneTurnMoves.RangeOf(UnitType.Air)));
        Assert.Equal([MovementBoard.Center], OneTurnMoves.Destinations(ground, UnitType.Missile, MovementBoard.Center, OneTurnMoves.RangeOf(UnitType.Missile)));
        Assert.Empty(OneTurnMoves.Destinations(ground, UnitType.Air, HexCell.Parse("83391bfffffffff"), OneTurnMoves.RangeOf(UnitType.Air)));
    }
}
