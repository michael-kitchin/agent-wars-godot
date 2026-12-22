using AgentWars.Core.Battles;
using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Combat;

/// <summary>Checks hit numbers, cover, the origin bonus and the casualty order.</summary>
/// <remarks>
/// <para>Purpose: Ports the hit threshold, strategic cover, origin bonus and casualty order cases of the reference.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The reference's numbers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HitNumbersTests
{
    /// <summary>The attack number is the printed number less weather, plus the origin bonus.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the basic threshold case and the cases of the floor and cap.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Numbers from the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAttackNumberIsPrintedLessWeatherPlusOrigin()
    {
        Assert.Equal(10, HitNumbers.Attack(UnitType.Armor, 0, 0, 0, 0));
        Assert.Equal(7, HitNumbers.Attack(UnitType.Armor, 3, 0, 0, 0));
        Assert.Equal(9, HitNumbers.Attack(UnitType.Armor, 3, 0, 2, 0));
        Assert.Equal(2, HitNumbers.Attack(UnitType.Infantry, 5, 0, 0, 0));
        Assert.Equal(17, HitNumbers.Attack(UnitType.Armor, 0, 0, 4, 4));
        Assert.Equal(6, HitNumbers.Attack(UnitType.Armor, 3, 1, 0, 0));
        Assert.Equal(12, HitNumbers.Attack(UnitType.Armor, 0, 0, 0, 2));
        Assert.Equal(14, HitNumbers.Attack(UnitType.Armor, 0, 0, 4, 0));
        Assert.Equal(8, HitNumbers.Attack(UnitType.Armor, 0, 2, 0, 0));
        Assert.Equal(3, HitNumbers.Attack(UnitType.Armor, 5, 2, 0, 0));
        Assert.Equal(7, HitNumbers.Attack(UnitType.Armor, 5, 2, 4, 0));
        Assert.Equal(6, HitNumbers.Attack(UnitType.Infantry, 5, 0, 4, 0));
        Assert.Equal(4, HitNumbers.Attack(UnitType.Infantry, 0, 2, 2, 0));
        Assert.Equal(17, HitNumbers.Attack(UnitType.Armor, 0, 0, 4, 10));
        Assert.All(new[] { UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air }, type =>
        {
            Assert.InRange(HitNumbers.Attack(type, 5, 2, 0, 0), 2, 17);
            Assert.InRange(HitNumbers.Attack(type, 0, 0, 4, 2), 2, 17);
        });
        Assert.Equal(0, HitNumbers.Attack(UnitType.Missile, 0, 0, 0, 0));
    }

    /// <summary>A defense number is printed plus bonuses and ignores cover.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the defense cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 7 plus bonuses up to 17, and 0 for a missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADefenseNumberIsPrintedPlusBonuses()
    {
        Assert.Equal(7, HitNumbers.Defense(UnitType.Armor, 0, 0));
        Assert.Equal(9, HitNumbers.Defense(UnitType.Armor, 2, 0));
        Assert.Equal(9, HitNumbers.Defense(UnitType.Armor, 0, 2));
        Assert.Equal(11, HitNumbers.Defense(UnitType.Infantry, 4, 0));
        Assert.Equal(3, HitNumbers.Defense(UnitType.Air, 0, 0));
        Assert.Equal(13, HitNumbers.Defense(UnitType.Naval, 4, 2));
        Assert.Equal(17, HitNumbers.Defense(UnitType.Naval, 4, 8));
        Assert.Equal(0, HitNumbers.Defense(UnitType.Missile, 4, 2));
    }

    /// <summary>Casualties are taken missiles last, then by defense, then by type.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the casualty order, where an air unit dies first.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Air, infantry, armor, naval, missile after a stable sort.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CasualtiesAreTakenAirFirstAndMissilesLast()
    {
        UnitType[] sorted = [.. new[] { UnitType.Missile, UnitType.Naval, UnitType.Armor, UnitType.Air, UnitType.Infantry }.OrderBy(type => type, Comparer<UnitType>.Create(CombatValues.CompareCasualtyOrder))];
        Assert.Equal([UnitType.Air, UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Missile], sorted);
        Assert.Equal([3, 7, 7, 7, 0], new[] { UnitType.Air, UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Missile }.Select(CombatValues.Defense));
        Assert.Equal([0, 1, 2, 3, 0], new[] { UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile }.Select(CombatValues.WeaponRange));
        Assert.Equal([3, 10, 7, 10, 10], new[] { UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile }.Select(CombatValues.Attack));
    }

    /// <summary>A missile's hit numbers stay 0 even with an origin and tech bonus.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the missile threshold case of the reference, where bonuses never lift a missile's numbers.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 0 for both the attack and the defense number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissileHitNumberStaysZeroWithBonuses()
    {
        Assert.Equal(0, HitNumbers.Attack(UnitType.Missile, 0, 0, 4, 4));
        Assert.Equal(0, HitNumbers.Defense(UnitType.Missile, 4, 4));
    }

    /// <summary>The strategic lookup reads the terrain kind of a hex and gives 0 for an unlisted hex.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the strategic cover case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Cover equal to the rules for the hex's kind and traits, and 0 for a hex not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StrategicCoverFollowsTheHexAndIsZeroOffTheMap()
    {
        GameMap map = RecordedStates.MapOf("caribbean");
        StrategicHex forest = map.Hexes.Values.First(hex => hex.Terrain == TerrainKind.Forest && !hex.Traits.IsRugged && !hex.Traits.IsCity);
        Assert.Equal(2, HitNumbers.Cover(map, forest.Cell, TerrainCoverShooter.Surface));
        Assert.Equal(1, HitNumbers.Cover(map, forest.Cell, TerrainCoverShooter.Air));
        StrategicHex plains = map.Hexes.Values.First(hex => hex.Terrain == TerrainKind.Plains && !hex.Traits.IsRugged && !hex.Traits.IsCity);
        Assert.Equal(0, HitNumbers.Cover(map, plains.Cell, TerrainCoverShooter.Surface));
        Assert.Equal(0, HitNumbers.Cover(map, HexGrid.ResolutionZeroCells()[0], TerrainCoverShooter.Surface));
    }

    /// <summary>The origin bonus is 2 at low and 4 at high in the hex of the unit's area, and a null area never matches.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the strategic origin bonus cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 0 when off or in another area, 2 at low, 4 at high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOriginBonusNeedsTheMajorityArea()
    {
        GameMap map = RecordedStates.MapOf("global");
        KeyValuePair<HexCell, string> home = map.MajorityAreas.First();
        HexCell elsewhere = map.MajorityAreas.First(pair => !string.Equals(pair.Value, home.Value, StringComparison.Ordinal)).Key;
        MatchUnit local = Unit(map, home.Key, new UnitOrigin(home.Key, null, TerrainKind.Plains, false) { Country = new BirthCountry(home.Value, null) });
        Assert.Equal(2, HitNumbers.OriginBonus(map, new MatchBonuses(BonusLevel.Low, BonusLevel.Off, BonusLevel.Off, BonusLevel.Off, 1), local, home.Key));
        Assert.Equal(4, HitNumbers.OriginBonus(map, new MatchBonuses(BonusLevel.High, BonusLevel.Off, BonusLevel.Off, BonusLevel.Off, 1), local, home.Key));
        Assert.Equal(0, HitNumbers.OriginBonus(map, MatchBonuses.Off, local, home.Key));
        Assert.Equal(0, HitNumbers.OriginBonus(map, MatchBonuses.Default, local, elsewhere));
        MatchUnit nobody = Unit(map, home.Key, new UnitOrigin(home.Key, null, TerrainKind.Plains, false));
        Assert.Equal(0, HitNumbers.OriginBonus(map, MatchBonuses.Default, nobody, home.Key));
    }

    /// <summary>On a regional map the origin bonus applies in the hex whose majority is the unit's own area.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the corrected rule. The reference compared an area ID with a country name, so the bonus never applied on a region. The estimate tools use the same rule.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 2 at low and 4 at high in the unit's own area, 0 in another area, 0 with the bonus off, and the same number from the assessment fields.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOriginBonusAppliesOnARegionalMapInTheUnitsOwnArea()
    {
        GameMap map = RecordedStates.MapOf("western_europe");
        KeyValuePair<HexCell, string> home = map.MajorityAreas.First();
        HexCell otherArea = map.MajorityAreas.First(pair => !string.Equals(pair.Value, home.Value, StringComparison.Ordinal)).Key;
        MatchUnit local = Unit(map, home.Key, new UnitOrigin(home.Key, null, TerrainKind.Plains, false) { Area = new OriginArea(home.Value, home.Value, null, null) });
        MatchBonuses low = new(BonusLevel.Low, BonusLevel.Off, BonusLevel.Off, BonusLevel.Off, 1);
        MatchBonuses high = new(BonusLevel.High, BonusLevel.Off, BonusLevel.Off, BonusLevel.Off, 1);
        Assert.Equal(2, HitNumbers.OriginBonus(map, low, local, home.Key));
        Assert.Equal(4, HitNumbers.OriginBonus(map, high, local, home.Key));
        Assert.Equal(0, HitNumbers.OriginBonus(map, low, local, otherArea));
        Assert.Equal(0, HitNumbers.OriginBonus(map, MatchBonuses.Off, local, home.Key));
        foreach (HexCell cell in new[] { home.Key, otherArea })
        {
            Assert.Equal(HitNumbers.OriginBonus(map, high, local, cell), UnitBonusFields.OriginAmount(map, high, local, cell));
        }
    }

    /// <summary>Where a battle's cell and the strategic hex name the same area, the battle and the hex give the unit the same bonus.</summary>
    /// <remarks>
    /// <para>Purpose: A battle names the origin area of each tactical cell and the strategic rule names the majority area of the hex, so the two can differ inside a hex that holds several areas. Where they name the same area, the numbers must be equal.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: For the cells of Western Europe whose area is the majority area of their hex, a unit born there gets the high bonus from the hex rule, and the battle's naming of the cell gives the same area.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleCellAndItsHexAgreeWhereTheyNameTheSameArea()
    {
        GameMap map = RecordedStates.MapOf("western_europe");
        MatchBonuses high = new(BonusLevel.High, BonusLevel.Off, BonusLevel.Off, BonusLevel.Off, 1);
        int agreeing = 0;
        foreach ((HexCell cell, OriginArea area) in map.OriginAreas)
        {
            HexCell hex = HexGrid.Parent(cell, map.Profile.Resolutions.Strategic) is var parent && map.MajorityAreas.ContainsKey(parent) ? parent : cell;
            if (!map.MajorityAreas.TryGetValue(hex, out string? majority) || !string.Equals(majority, area.Id, StringComparison.Ordinal))
            {
                continue;
            }

            agreeing++;
            MatchUnit born = Unit(map, hex, new UnitOrigin(hex, null, TerrainKind.Plains, false) { Area = area });
            Assert.Equal(4, HitNumbers.OriginBonus(map, high, born, hex));
            Assert.Equal(area.Id, BattleCountries.NamesFor(map, [cell])[0].Name);
        }

        Assert.True(agreeing > 0);
    }

    /// <summary>Makes a unit with an origin.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the case above.</para>
    /// <para>When to use: By the case above.</para>
    /// <para>Expected outcome: An infantry unit of an AI side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="origin">The origin.</param>
    private static MatchUnit Unit(GameMap map, HexCell cell, UnitOrigin origin) =>
        new(new UnitId(new AgentWars.Core.Seats.SideCode(AgentWars.Core.Seats.SeatKind.Ai, 1), UnitType.Infantry, 1), Owner.Neutral, cell, origin, 1);
}
