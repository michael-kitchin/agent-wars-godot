using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Fog;

/// <summary>Tests the hexes that moves cross.</summary>
/// <remarks>
/// <para>Purpose: Checks which unit types and owners count and that cells off the map are skipped.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TraversalTests
{
    /// <summary>A seat crosses hexes with infantry, armor and naval units, and air and missiles cross none for control.</summary>
    /// <remarks>
    /// <para>Purpose: Ports collectTraversedHexesByPlayer.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the first three types give an entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatCountsInfantryArmorAndNavalOnly()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        HexCell to = FogFixture.Ring(center, 3)[0];
        IReadOnlySet<HexCell> cells = FogFixture.Map.Hexes.Keys.ToHashSet();
        UnitType[] types = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile];
        MatchUnit[] units = [.. types.Select((type, index) => FogFixture.Unit(seat, type, index + 1, center))];
        IReadOnlyDictionary<Owner, ImmutableSortedSet<HexCell>> crossed = Traversal.Collect(cells, units, units.Select(unit => new UnitMove(unit.Id, to)));
        Assert.Equal(HexRange.Path(center, to)!.Value.Order(), crossed[Owner.Of(seat.Id)].Order());
        foreach (UnitType type in types)
        {
            MatchUnit unit = units.Single(candidate => candidate.Type == type);
            bool counts = Traversal.Collect(cells, units, [new UnitMove(unit.Id, to)]).ContainsKey(Owner.Of(seat.Id));
            Assert.Equal(type is UnitType.Infantry or UnitType.Armor or UnitType.Naval, counts);
        }
    }

    /// <summary>Neutral crosses hexes with infantry and armor and not with ships.</summary>
    /// <remarks>
    /// <para>Purpose: Neutral takes land only.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Infantry and armor give an entry for Neutral. A ship does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NeutralCountsOnlyInfantryAndArmor()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        HexCell to = FogFixture.Ring(center, 3)[0];
        IReadOnlySet<HexCell> cells = FogFixture.Map.Hexes.Keys.ToHashSet();
        MatchUnit infantry = FogFixture.NeutralUnit(seat, 1, center);
        MatchUnit armor = infantry with { Id = infantry.Id with { Type = UnitType.Armor } };
        MatchUnit naval = infantry with { Id = infantry.Id with { Type = UnitType.Naval } };
        Assert.True(Traversal.Collect(cells, [infantry], [new UnitMove(infantry.Id, to)]).ContainsKey(Owner.Neutral));
        Assert.True(Traversal.Collect(cells, [armor], [new UnitMove(armor.Id, to)]).ContainsKey(Owner.Neutral));
        Assert.Empty(Traversal.Collect(cells, [naval], [new UnitMove(naval.Id, to)]));
    }

    /// <summary>A cell that is not on the map is left out of the crossed hexes, and a move of a unit that does not exist is ignored.</summary>
    /// <remarks>
    /// <para>Purpose: A straight path on a regional map can leave it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only map cells are returned, and no entry exists for the unknown unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CellsOffTheMapAreSkippedAndUnknownUnitsIgnored()
    {
        MatchState start = FogFixture.Start([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        HexCell center = FogFixture.Center(start);
        MatchSeat seat = start.Seats[0];
        HexCell to = FogFixture.Ring(center, 3)[0];
        IReadOnlySet<HexCell> cells = FogFixture.Map.Hexes.Keys.ToHashSet();
        MatchUnit unit = FogFixture.Unit(seat, UnitType.Infantry, 1, center);
        HashSet<HexCell> mapped = [center];
        IReadOnlyDictionary<Owner, ImmutableSortedSet<HexCell>> crossed = Traversal.Collect(mapped, [unit], [new UnitMove(unit.Id, to), new UnitMove(new UnitId(seat.Code, UnitType.Air, 7), to)]);
        Assert.Equal([center], crossed[Owner.Of(seat.Id)]);
        Assert.Single(crossed);
    }
}
